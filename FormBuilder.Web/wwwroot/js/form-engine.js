'use strict';
// The browser renderer is for UX. Business/Validation performs authoritative server checks.
window.FormEngine = (() => {
  const types = ['text', 'email', 'number', 'date', 'textarea', 'select', 'radio', 'checkbox'];
  const textRules = ['any', 'letters', 'digits', 'alphanumeric'];
  const elem = (tag, css, text) => {
    const e = document.createElement(tag);
    if (css) e.className = css;
    if (text !== undefined) e.textContent = text;
    return e;
  };
  function parse(json) {
    const definition = typeof json === 'string' ? JSON.parse(json) : json;
    if (!definition || !Array.isArray(definition.fields) || !definition.fields.length || definition.fields.length > 40)
      throw new Error('Definition must contain 1–40 fields.');
    const names = new Set();
    for (const field of definition.fields) {
      if (!field || !/^[A-Za-z][A-Za-z0-9_-]{0,49}$/.test(field.id || '') || names.has(field.id))
        throw new Error('Field IDs must be unique and start with a letter.');
      names.add(field.id);
      if (!field.label || !types.includes(field.type)) throw new Error(`Invalid label/type for ${field.id}.`);
      const rule = field.textRule ?? 'any';
      if (!textRules.includes(rule) || (rule !== 'any' && !['text', 'textarea'].includes(field.type)))
        throw new Error(`Invalid character rule for ${field.id}.`);
      if (field.minLength != null && (!Number.isInteger(field.minLength) || field.minLength < 0 || field.minLength > 5000))
        throw new Error(`Invalid minimum length for ${field.id}.`);
      if (field.maxLength != null && (!Number.isInteger(field.maxLength) || field.maxLength < 1 || field.maxLength > 5000))
        throw new Error(`Invalid maximum length for ${field.id}.`);
      if (field.minLength != null && field.maxLength != null && field.minLength > field.maxLength)
        throw new Error(`Minimum length exceeds maximum length for ${field.id}.`);
      if (field.min != null && field.max != null && Number(field.min) > Number(field.max))
        throw new Error(`Minimum number exceeds maximum for ${field.id}.`);
      if (['select', 'radio'].includes(field.type) && (!Array.isArray(field.options) || !field.options.length))
        throw new Error(`Field ${field.id} needs options.`);
    }
    for (const field of definition.fields) {
      if (field.visibleWhen && (!names.has(field.visibleWhen.field) || field.visibleWhen.field === field.id))
        throw new Error(`Invalid conditional field ${field.id}.`);
      if (field.equalsField && (!names.has(field.equalsField) || field.equalsField === field.id))
        throw new Error(`Invalid comparison for ${field.id}.`);
    }
    return definition;
  }
  function visible(field, values) {
    return !field.visibleWhen || String(values[field.visibleWhen.field] ?? '') === String(field.visibleWhen.equals);
  }
  function getInputValue(field, wrapper) {
    if (field.type === 'radio') return wrapper.querySelector('input:checked')?.value ?? '';
    const input = wrapper.querySelector('[data-field-input]');
    return field.type === 'checkbox' ? Boolean(input?.checked) : input?.value ?? '';
  }
  function makeField(field, value, onInput) {
    const wrap = elem('div', 'live-field'); wrap.dataset.fieldId = field.id;
    const label = elem('label', 'live-label', field.label + (field.required ? ' *' : ''));
    wrap.append(label);
    const controlId = 'f_' + field.id;
    let input;
    if (field.type === 'textarea') {
      input = elem('textarea', 'live-input'); input.rows = 3;
    } else if (field.type === 'select') {
      input = elem('select', 'live-input');
      input.append(elem('option', '', 'Select an option...'));
      input.firstChild.value = '';
      for (const option of field.options || []) {
        const opt = elem('option', '', option); opt.value = option; input.append(opt);
      }
    } else if (field.type === 'radio') {
      input = elem('div', 'radio-options');
      for (const [idx, option] of (field.options || []).entries()) {
        const row = elem('label', 'radio-option');
        const radio = document.createElement('input'); radio.type = 'radio'; radio.name = controlId; radio.value = option;
        radio.checked = value === option;
        row.append(radio, document.createTextNode(option)); input.append(row);
      }
    } else {
      input = document.createElement('input');
      input.className = 'live-input';
      input.type = field.type === 'checkbox' ? 'checkbox' : field.type;
      if (field.type === 'checkbox') input.checked = value === true || value === 'true';
      if (field.type === 'number') {
        if (field.min != null) input.min = field.min;
        if (field.max != null) input.max = field.max;
      }
    }
    if (field.type !== 'radio') {
      input.id = controlId;
      input.dataset.fieldInput = 'true';
      input.setAttribute('aria-describedby', 'error_' + field.id);
      if (field.type !== 'checkbox') input.value = value ?? '';
      if (field.placeholder && field.type !== 'select') input.placeholder = field.placeholder;
      if (field.minLength != null) input.minLength = field.minLength;
      if (field.maxLength != null) input.maxLength = field.maxLength;
    }
    if (field.type === 'checkbox') { label.prepend(input); label.classList.add('checkbox-inline'); }
    else { label.htmlFor = controlId; wrap.append(input); }
    const errorLabel = elem('span', 'field-error');
    errorLabel.id = 'error_' + field.id;
    errorLabel.setAttribute('aria-live', 'polite');
    wrap.append(errorLabel);
    wrap.addEventListener('input', onInput);
    wrap.addEventListener('change', onInput);
    return wrap;
  }
  function validate(definition, values) {
    const errors = {};
    for (const field of definition.fields) {
      if (!visible(field, values)) continue;
      const val = values[field.id];
      const original = String(val ?? '');
      const text = original.trim();
      if (field.required && (!text || (field.type === 'checkbox' && val !== true)))
        { errors[field.id] = 'This field is required.'; continue; }
      if (!text || val === false) continue;
      if (field.type === 'email' && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(text)) errors[field.id] = 'Please enter a valid email.';
      else if (field.type === 'number' && (!Number.isFinite(Number(text)) ||
        (field.min != null && Number(text) < field.min) || (field.max != null && Number(text) > field.max)))
        errors[field.id] = 'Number is outside the allowed range.';
      else if (field.type === 'date' && !/^\d{4}-\d{2}-\d{2}$/.test(text)) errors[field.id] = 'Invalid date.';
      else if (field.minLength != null && original.length < field.minLength) errors[field.id] = `Minimum ${field.minLength} characters.`;
      else if (field.maxLength != null && original.length > field.maxLength) errors[field.id] = `Maximum ${field.maxLength} characters.`;
      else if (['text', 'textarea'].includes(field.type) && field.textRule === 'letters' &&
        !/^[\p{L}\p{M} '\-’]+$/u.test(original)) errors[field.id] = 'Use letters, spaces, hyphens or apostrophes only.';
      else if (['text', 'textarea'].includes(field.type) && field.textRule === 'digits' &&
        !/^[0-9]+$/.test(original)) errors[field.id] = 'Use digits (0–9) only.';
      else if (['text', 'textarea'].includes(field.type) && field.textRule === 'alphanumeric' &&
        !/^[\p{L}\p{M}0-9 ]+$/u.test(original)) errors[field.id] = 'Use letters, digits and spaces only.';
      else if (['select', 'radio'].includes(field.type) && !field.options.includes(text)) errors[field.id] = 'Invalid choice.';
      else if (field.equalsField && text !== String(values[field.equalsField] ?? '')) errors[field.id] = 'Values do not match.';
    }
    return errors;
  }
  function render(definition, container, { preview = false } = {}) {
    const values = {};
    definition.fields.forEach(f => { values[f.id] = f.type === 'checkbox' ? false : ''; });
    function redraw() {
      container.replaceChildren();
      for (const field of definition.fields) {
        if (!visible(field, values)) continue;
        const wrap = makeField(field, values[field.id], evt => {
          const target = evt.currentTarget;
          values[field.id] = getInputValue(field, target);
          if (definition.fields.some(f => f.visibleWhen?.field === field.id)) redraw();
          else target.querySelector('.field-error').textContent = '';
        });
        container.append(wrap);
      }
    }
    redraw();
    return {
      values, redraw,
      errors(messages) {
        container.querySelectorAll('.field-error').forEach(el => { el.textContent = ''; });
        container.querySelectorAll('[aria-invalid]').forEach(el => el.removeAttribute('aria-invalid'));
        for (const [key, message] of Object.entries(messages || {})) {
          const wrap = [...container.querySelectorAll('[data-field-id]')].find(el => el.dataset.fieldId === key);
          if (wrap) {
            wrap.querySelector('.field-error').textContent = message;
            wrap.querySelectorAll('input, textarea, select').forEach(input => input.setAttribute('aria-invalid', 'true'));
          }
        }
      },
      answers() {
        const result = {};
        for (const field of definition.fields) if (visible(field, values)) result[field.id] = values[field.id];
        return result;
      }
    };
  }
  return { parse, render, validate, visible, types, textRules };
})();
