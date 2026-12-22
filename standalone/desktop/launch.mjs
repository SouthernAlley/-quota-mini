import {desktopAction} from '../lib/desktop.mjs';
try {
  const result=await desktopAction(process.argv[2]);
  console.log(result.status);
} catch {
  console.error('Quota Mini could not start.');
  process.exitCode=1;
}
