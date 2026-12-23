// 页面脚本：创建 .NET WebAssembly 运行时并运行 Main。
// 不用 dotnet.run()：它在 Main 返回后会退出运行时，而这里 Main 只做初始化，之后由浏览器事件驱动。
import { createAwAuiRuntime } from './_content/AwAUI.Browser/awaui-boot.js';

function showBootError(message) {
  let box = document.getElementById('boot-error');
  if (!box) {
    box = document.createElement('pre');
    box.id = 'boot-error';
    box.style.cssText =
      'position:fixed;left:12px;top:12px;right:12px;z-index:9999;margin:0;padding:10px 12px;' +
      'max-height:60vh;overflow:auto;white-space:pre-wrap;font:12px/1.5 Consolas,monospace;' +
      'color:#b91c1c;background:#fef2f2;border:1px solid #fecaca;border-radius:6px;';
    document.body.appendChild(box);
  }
  box.textContent += (box.textContent ? '\n' : '') + message;
}

window.addEventListener('error', (e) => showBootError('error: ' + (e.message || e.error)));
window.addEventListener('unhandledrejection', (e) => {
  const r = e.reason;
  showBootError('rejection: ' + (r && (r.stack || r.message || r) || r));
});

try {
  const runtime = await createAwAuiRuntime();
  const config = runtime.getConfig();
  await runtime.runMain(config.mainAssemblyName, []);
} catch (e) {
  showBootError('boot: ' + (e && (e.stack || e.message || e) || e));
}
