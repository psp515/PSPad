const visibleField = () =>
  [...document.querySelectorAll('[data-search-field] input')].find(input => input.offsetParent !== null);

const editable = target =>
  target instanceof HTMLElement &&
  (target.isContentEditable || ['INPUT', 'TEXTAREA', 'SELECT'].includes(target.tagName));

export function focusField() {
  const field = visibleField();
  if (!field) {
    return false;
  }
  field.focus();
  return true;
}

export function reveal(elementId) {
  document.getElementById(elementId)?.scrollIntoView({ block: 'nearest' });
}

export function subscribe(dotnetRef) {
  document.addEventListener('keydown', event => {
    const palette = (event.ctrlKey || event.metaKey) && !event.altKey && !event.shiftKey && event.key.toLowerCase() === 'k';
    const slash = event.key === '/' && !event.ctrlKey && !event.metaKey && !event.altKey && !editable(event.target);
    if (!palette && !slash) {
      return;
    }
    event.preventDefault();
    if (!focusField()) {
      dotnetRef.invokeMethodAsync('OpenSearch');
    }
  });
}
