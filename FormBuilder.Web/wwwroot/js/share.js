"use strict";
(() => {
  async function copyValue(sourceId, buttonId) {
    const source = document.getElementById(sourceId);
    const button = document.getElementById(buttonId);
    if (!source || !button || button.disabled) return;
    try {
      await navigator.clipboard.writeText(source.value);
      const previous = button.textContent;
      button.textContent = 'Copied ✓';
      window.setTimeout(() => { button.textContent = previous; }, 1800);
    } catch (error) {
      source.focus(); source.select();
      button.textContent = 'Select and copy manually';
    }
  }
  document.getElementById('copy-link')?.addEventListener('click', () => copyValue('share-url', 'copy-link'));
  document.getElementById('copy-embed')?.addEventListener('click', () => copyValue('embed-code', 'copy-embed'));
})();
