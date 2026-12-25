// What Uno tells the browser about this app: the same page elements a screen reader in the browser gets, as a tree in
// the shape Telekinesis gives on a desktop, so the X-ray and the hood read both with the same code.
globalThis.telekinesisTree = needYes => {
  const root = document.getElementById('uno-semantics-root');
  if (!root) return null;
  if (!root.firstElementChild) { document.getElementById('uno-enable-accessibility')?.click(); return null; } // Uno builds it when somebody asks
  const yes = new Set(JSON.parse(needYes)), roles = { button: 'push button', option: 'list item', listbox: 'list', textbox: 'entry', checkbox: 'check box', link: 'link', img: 'image', group: 'panel', dialog: 'panel', switch: 'toggle button' };
  const own = e => [...e.childNodes].filter(n => n.nodeType === 3).map(n => n.data).join('').trim();
  const read = e => {
    const tag = e.tagName, said = e.getAttribute('role');
    if (said === 'scrollbar' || e.getAttribute('aria-hidden') === 'true') return null;
    const words = own(e), name = e.getAttribute('aria-label') ?? words, box = e.getBoundingClientRect();
    const types = tag === 'INPUT' || tag === 'TEXTAREA';
    const role = roles[said] ?? (tag === 'BUTTON' ? 'push button' : types ? 'entry' : /^H[1-6]$/.test(tag) ? 'heading' : e.children.length ? 'panel' : 'label');
    const node = { NativeRole: role, Name: name, States: 2 | (e.getAttribute('aria-selected') === 'true' ? 16 : 0) | (types ? 512 : 0),
      Bounds: { X: box.x, Y: box.y, Width: box.width, Height: box.height }, Children: [...e.children].map(read).filter(c => c) };
    if (types && e.type !== 'password') node.Text = e.value;
    if (role === 'push button' && yes.has(name)) node.RequiresConfirmation = true;
    return node;
  };
  return JSON.stringify({ NativeRole: 'frame', Name: document.title, States: 2, Bounds: { X: 0, Y: 0, Width: innerWidth, Height: innerHeight }, Children: [...root.children].map(read).filter(c => c) });
};
// Uno makes these elements again when a page changes. Somebody who was typing in one of them would lose the cursor:
// when the element with the focus is taken away, its twin gets the focus back, unless the person went somewhere else.
document.addEventListener('focusout', ({ target, relatedTarget }) => {
  if (relatedTarget || !target.closest?.('#uno-semantics-root')) return;
  const name = target.getAttribute('aria-label'), tag = target.tagName, until = performance.now() + 2000;
  const look = () => {
    if (target.isConnected || (document.activeElement && document.activeElement !== document.body)) return;
    const twin = [...document.querySelectorAll(`#uno-semantics-root ${tag}`)].find(e => e.getAttribute('aria-label') === name);
    if (twin) twin.focus({ preventScroll: true });
    else if (performance.now() < until) setTimeout(look, 50);
  };
  if (name) setTimeout(look, 0);
}, true);
