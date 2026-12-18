'use strict';
(() => {
  const mount = document.getElementById('public-form'); if (!mount) return;
  const record = JSON.parse(mount.dataset.record);
  const display = document.getElementById('submission-fields');
  const message = document.getElementById('submission-message');
  const button = document.getElementById('submit-form');
  const progressLabel = document.getElementById('public-progress-label');
  const progressNote = document.getElementById('public-progress-note');
  const progressTrack = document.getElementById('public-progress-track');
  const progressFill = document.getElementById('public-progress-fill');
  let definition, form;
  try {
    definition = FormEngine.parse(JSON.parse(record.DefinitionJson));
    form = FormEngine.render(definition, display);
  } catch (err) {
    message.textContent = 'Form configuration error: ' + err.message;
    message.classList.remove('hidden');
    button.disabled = true;
    return;
  }
  const show = (text, error = false) => {
    message.textContent = text;
    message.classList.remove('hidden');
    message.classList.toggle('error', error);
    message.classList.toggle('success', !error);
  };
  function updateProgress() {
    const values = form.answers();
    const required = definition.fields.filter(f => f.required && FormEngine.visible(f, values));
    const complete = required.filter(f => {
      const value = values[f.id];
      return f.type === 'checkbox' ? value === true : String(value ?? '').trim().length > 0;
    }).length;
    const percentage = required.length ? Math.round(complete / required.length * 100) : 100;
    progressLabel.textContent = required.length ? `${complete} of ${required.length} required fields filled` : 'No required fields';
    progressNote.textContent = required.length ? 'Fields with * are required. Values are checked before sending.' : 'All fields on this form are optional.';
    progressFill.style.width = percentage + '%';
    progressTrack.setAttribute('aria-valuenow', String(percentage));
  }
  display.addEventListener('input', updateProgress);
  display.addEventListener('change', updateProgress);
  updateProgress();
  document.getElementById('submission-form').addEventListener('submit', async event => {
    event.preventDefault();
    const answers = form.answers();
    const errors = FormEngine.validate(definition, answers);
    form.errors(errors);
    if (Object.keys(errors).length) {
      show('Please correct the highlighted fields before submitting.', true);
      const firstError = display.querySelectorAll('[data-field-id]');
      for (const wrapper of firstError) {
        if (!Object.hasOwn(errors, wrapper.dataset.fieldId)) continue;
        const input = wrapper.querySelector('input, textarea, select');
        if (input) input.focus();
        break;
      }
      return;
    }
    button.disabled = true;
    button.textContent = 'Submitting...';
    try {
      const endpoint = mount.dataset.embed === 'true' ? `/embed/${record.Slug}/submit` : `/f/${record.Slug}/submit`;
      const response = await window.FormBuilderApi.apiRequest(endpoint, 'POST', { answers });
      show(`Response #${response.submissionId} saved successfully. Thank you!`);
      document.getElementById('submission-form').remove();
      progressLabel.textContent = 'Form submitted ✓';
      progressNote.textContent = 'Your response has been recorded.';
      progressFill.style.width = '100%';
      progressTrack.setAttribute('aria-valuenow', '100');
    } catch (err) {
      show(err.message, true);
      button.disabled = false;
      button.textContent = 'Send response ↗';
    }
  });
})();
