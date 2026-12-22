import test from 'node:test';
import assert from 'node:assert/strict';
import { normalizeQuota, QuotaError, readQuota } from '../lib/codex-quota.mjs';
const window = (usedPercent, windowDurationMins, resetsAt = 1900000000) => ({ usedPercent, windowDurationMins, resetsAt });
const fixture = { rateLimitsByLimitId: { codex: { primary: window(24.5, 300), secondary: window(10, 10080) } } };

test('displays remaining, not used; selects the Codex pool and strips unknown private fields', () => {
  const input = structuredClone(fixture);
  input.accessToken = 'NEVER_RETURN_THIS';
  input.rateLimitsByLimitId.codex.email = 'private@example.test';
  input.rateLimits = { primary: window(99, 300) };
  const result = normalizeQuota(input, 1700000000000);
  assert.equal(result.short.remainingPercent, 75.5);
  assert.equal(result.weekly.remainingPercent, 90);
  assert.equal(result.updatedAt, '2023-11-14T22:13:20.000Z');
  assert.doesNotMatch(JSON.stringify(result), /NEVER_RETURN_THIS|private@example|email|accessToken/);
});

test('matches windows by duration, including reversed order and a missing short window', () => {
  const result = normalizeQuota({ rateLimits: { primary: window(2, 10080), secondary: window(35, 300) } });
  assert.equal(result.short.remainingPercent, 65);
  assert.equal(result.weekly.remainingPercent, 98);
  const weeklyOnly = normalizeQuota({ rateLimits: { primary: null, secondary: window(25, 10080) } });
  assert.equal(weeklyOnly.short, null);
  assert.equal(weeklyOnly.weekly.remainingPercent, 75);
});

test('never relabels another product or an ambiguous multi-pool fallback as Codex', () => {
  const primary = window(40, 300);
  assert.throws(() => normalizeQuota({ rateLimits: { limitId: 'other', primary } }), QuotaError);
  assert.throws(() => normalizeQuota({ rateLimitsByLimitId: { other: { primary } }, rateLimits: { primary } }), QuotaError);
  assert.throws(() => normalizeQuota({ rateLimitsByLimitId: { codex: { limitId: 'other', primary } } }), QuotaError);
});

test('preserves legacy single-pool responses and explicitly identified Codex fallbacks', () => {
  const primary = window(25, 15);
  assert.equal(normalizeQuota({ rateLimits: { primary } }).short.windowMinutes, 15);
  assert.equal(normalizeQuota({ rateLimitsByLimitId: {}, rateLimits: { primary } }).short.remainingPercent, 75);
  const result = normalizeQuota({ rateLimitsByLimitId: { other: { primary: window(90, 300) } }, rateLimits: { limitId: 'codex', primary } });
  assert.equal(result.short.remainingPercent, 75);
});

test('malformed reset timestamps cannot crash date formatting', () => {
  const result = normalizeQuota({ rateLimits: { primary: window(25, Infinity, 1e300) } });
  assert.equal(result.short.remainingPercent, 75);
  assert.equal(result.short.resetsAt, null);
  assert.equal(result.short.windowMinutes, null);
});

test('never invents 100% when limits are unavailable, and clamps out-of-range values', () => {
  assert.throws(() => normalizeQuota({}), QuotaError);
  assert.throws(() => normalizeQuota({ rateLimits: { primary: window(NaN, 300) } }), QuotaError);
  const result = normalizeQuota({ rateLimits: { primary: window(150, 300), secondary: window(-20, 10080) } });
  assert.equal(result.short.remainingPercent, 0);
  assert.equal(result.weekly.remainingPercent, 100);
});

test('a missing reader runtime fails safely without an auth-file fallback', async () => {
  await assert.rejects(readQuota({ executable: 'quota-mini-nonexistent-runtime-777', timeoutMs: 2000 }), error => {
    assert.equal(error.code, 'runtime');
    assert.doesNotMatch(error.message, /auth\.json|token/i);
    return true;
  });
});
