const transparent = 'rgba(0, 0, 0, 0)';

export function sync() {
  requestAnimationFrame(() => {
    const ground = getComputedStyle(document.body).backgroundColor;
    if (!ground || ground === transparent) {
      return;
    }
    let meta = document.querySelector('meta[name="theme-color"]');
    if (!meta) {
      meta = document.createElement('meta');
      meta.setAttribute('name', 'theme-color');
      document.head.appendChild(meta);
    }
    meta.setAttribute('content', ground);
  });
}
