'use strict';
(() => {
  const mount = document.getElementById('editor-app'); if (!mount) return;
  const $ = sel => document.querySelector(sel);
  let record = JSON.parse(mount.dataset.initial || 'null');
  let definition = record ? FormEngine.parse(JSON.parse(record.DefinitionJson)) :
    { fields: [{ id: 'fullName', label: 'Full name', type: 'text', required: true, placeholder: 'Your full name' },
               { id: 'email', label: 'Email', type: 'email', required: true, placeholder: 'you@example.com' }] };
  let selected = definition.fields[0]?.id ?? null;
  let serial = 0;
  let settingSerial = 0;
  let isDirty = false;
  let jsonBaseline = "";
  $('#form-title').value = record?.Title || 'Untitled form';
  $('#form-description').value = record?.Description || '';
  $('#form-published').checked = record?.IsPublished || false;
  $('#form-multiple').checked = record ? record.AllowMultipleResponses : true;

  function message(text, error = false) {
    const el = $('#editor-message'); el.textContent = text; el.classList.remove('hidden');
    el.classList.toggle('error', error); el.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
  }
  function markDirty() {
    isDirty = true;
    $('#save-status').textContent = '● UNSAVED CHANGES';
    $('#save-status').classList.add('draft');
    $('#save-status').classList.remove('online');
  }
  window.addEventListener('beforeunload', event => {
    if (!isDirty) return;
    event.preventDefault();
    event.returnValue = '';
  });
  function fieldNode(field) {
    const item = document.createElement('button'); item.type = 'button';
    item.className = 'field-item' + (selected === field.id ? ' active' : '');
    item.setAttribute('aria-pressed', String(selected === field.id));
    const left = document.createElement('span'); left.className = 'field-item-label'; left.textContent = field.label;
    const right = document.createElement('small'); right.textContent = field.type + (field.required ? ' · required' : '');
    item.append(left, right); item.addEventListener('click', () => { selected = field.id; renderVisual(); });
    return item;
  }
  const make = (tag, text, cls) => { const el = document.createElement(tag); if (text) el.textContent = text; if (cls) el.className = cls; return el; };
  function addSetting(parent, title, value, onChange, { type = 'text', list = null, commitOnly = false } = {}) {
    const line = make('div', null, 'field'); const label = make('label', title); let control;
    if (list) {
      control = make('select');
      for (const [v, name] of list) { const o = make('option', name); o.value = v; control.append(o); }
      control.value = String(value ?? '');
    } else if (type === 'textarea') control = make('textarea');
    else { control = make('input'); control.type = type; }
    control.id = 'setting_' + (++settingSerial);
    label.htmlFor = control.id;
    if (type === 'checkbox') control.checked = Boolean(value);
    else if (!list) control.value = value ?? '';
    control.addEventListener(type === 'checkbox' || list || commitOnly ? 'change' : 'input', () => {
      const changed = onChange(type === 'checkbox' ? control.checked : control.value);
      if (changed === false) { control.value = value; return; }
      markDirty();
      if (title === 'Label' || title === 'Required?')
        $('#field-list').replaceChildren(...definition.fields.map(fieldNode));
    });
    line.append(label, control); parent.append(line);
  }
  function renderProperties() {
    const container = $('#field-properties'); container.replaceChildren();
    const field = definition.fields.find(f => f.id === selected);
    if (!field) { container.append(make('p', 'Select a field to customize.', 'muted')); return; }
    addSetting(container, 'Label', field.label, v => { field.label = v; });
    addSetting(container, 'ID (JSON key)', field.id, v => {
      if (!/^[A-Za-z][A-Za-z0-9_-]{0,49}$/.test(v) || definition.fields.some(f => f !== field && f.id === v)) {
        message('Field ID must be unique, start with a letter and contain only letters, numbers, _ or - (max 50 characters).', true);
        return false;
      }
      const oldId = field.id;
      selected = field.id = v;
      definition.fields.forEach(other => {
        if (other.visibleWhen?.field === oldId) other.visibleWhen.field = v;
        if (other.equalsField === oldId) other.equalsField = v;
      });
      $('#field-list').replaceChildren(...definition.fields.map(fieldNode));
    }, { commitOnly: true });
    addSetting(container, 'Type', field.type, v => {
      field.type = v;
      if (!['text', 'textarea'].includes(v)) delete field.textRule;
      if (['select', 'radio'].includes(v) && (!Array.isArray(field.options) || !field.options.length))
        field.options = ['Option 1', 'Option 2'];
      renderVisual();
    },
      { list: FormEngine.types.map(t => [t, t.toUpperCase()]) });
    addSetting(container, 'Placeholder', field.placeholder, v => field.placeholder = v);
    addSetting(container, 'Required?', Boolean(field.required), v => field.required = v, { type: 'checkbox' });
    if (['select', 'radio'].includes(field.type)) addSetting(container, 'Options (one per line)',
      (field.options || []).join('\n'), v => field.options = v.split('\n').map(s => s.trim()).filter(Boolean), { type: 'textarea' });
    if (['text', 'textarea'].includes(field.type)) {
      addSetting(container, 'Allowed characters', field.textRule ?? 'any', v => field.textRule = v,
        { list: [
          ['any', 'Any text (letters, numbers, symbols)'],
          ['letters', 'Letters only (names, with spaces / - / apostrophe)'],
          ['digits', 'Digits only (0–9, e.g. student ID)'],
          ['alphanumeric', 'Letters and digits (plus spaces)']
        ] });
    }
    if (['text','textarea','email'].includes(field.type)) {
      addSetting(container, 'Minimum characters', field.minLength, v => field.minLength = v === '' ? null : Number(v), { type: 'number' });
      addSetting(container, 'Maximum characters', field.maxLength, v => field.maxLength = v === '' ? null : Number(v), { type: 'number' });
    }
    if (field.type === 'number') {
      addSetting(container, 'Minimum value', field.min, v => field.min = v === '' ? null : Number(v), { type: 'number' });
      addSetting(container, 'Maximum value', field.max, v => field.max = v === '' ? null : Number(v), { type: 'number' });
    }
    addSetting(container, 'Visible if this field...', field.visibleWhen?.field ?? '', v => {
        if (v === '') delete field.visibleWhen;
        else field.visibleWhen = { field: v, equals: field.visibleWhen?.equals ?? '' };
      }, { list: [['', 'Always visible'], ...definition.fields.filter(f => f.id !== field.id).map(f => [f.id, f.label])] });
    if (field.visibleWhen) addSetting(container, '...equals this value', field.visibleWhen.equals,
        v => field.visibleWhen.equals = v);
    addSetting(container, 'Must equal another field', field.equalsField ?? '', v => field.equalsField = v || null,
      { list: [['', 'No comparison'], ...definition.fields.filter(f => f.id !== field.id).map(f => [f.id, f.label])] });
    const buttons = make('div', null, 'button-row');
    const up = make('button', '↑ Move up', 'small-button'); up.type = 'button';
    const down = make('button', '↓ Move down', 'small-button'); down.type = 'button';
    const currentIndex = definition.fields.findIndex(f => f.id === selected);
    up.disabled = currentIndex === 0;
    down.disabled = currentIndex === definition.fields.length - 1;
    const del = make('button', 'Delete field', 'small-button danger'); del.type = 'button';
    const move = step => { const ix = definition.fields.findIndex(f=>f.id===selected); const nx=ix+step;
      if(nx<0 || nx>=definition.fields.length)return; [definition.fields[ix],definition.fields[nx]]=[definition.fields[nx],definition.fields[ix]];
      markDirty();renderVisual(); };
    up.addEventListener('click',()=>move(-1)); down.addEventListener('click',()=>move(1));
    del.addEventListener('click',()=>{definition.fields=definition.fields.filter(f=>f.id!==selected);
      selected=definition.fields[0]?.id??null;markDirty();renderVisual();});
    buttons.append(up,down,del); container.append(buttons);
  }
  function renderVisual() {
    $('#field-list').replaceChildren(...definition.fields.map(fieldNode));
    $('#field-count').textContent = definition.fields.length + ' fields';
    renderProperties();
  }
  function switchTab(tab) {
    const leavingJson = !$('#json-panel').classList.contains('hidden') && tab !== 'json';
    if (leavingJson && $('#json-source').value !== jsonBaseline &&
        !window.confirm('You have unapplied JSON edits. Leave this tab and discard those edits?')) return;
    document.querySelectorAll('.studio-tab').forEach(el => {
      const active = el.dataset.tab === tab;
      el.classList.toggle('active', active);
      el.setAttribute('aria-selected', String(active));
      el.tabIndex = active ? 0 : -1;
    });
    $('#visual-panel').classList.toggle('hidden',tab!=='visual');
    $('#json-panel').classList.toggle('hidden',tab!=='json');
    $('#preview-panel').classList.toggle('hidden',tab!=='preview');
    if (tab === 'json') {
      jsonBaseline = JSON.stringify(definition, null, 2);
      $('#json-source').value = jsonBaseline;
    }
    if (tab === 'preview') {
      try {
        const def = FormEngine.parse(definition);
        const preview = $('#editor-preview');
        preview.replaceChildren();
        const state = FormEngine.render(def,preview);
        const actionRow = make('div', null, 'preview-actions');
        const button = make('button', 'Test validation ↗', 'button primary');
        button.type = 'button';
        const result = make('p', 'Preview only · responses are not saved.', 'preview-result muted');
        result.setAttribute('role', 'status');
        result.setAttribute('aria-live', 'polite');
        button.addEventListener('click', () => {
          const errors = FormEngine.validate(def, state.answers());
          state.errors(errors);
          const count = Object.keys(errors).length;
          result.textContent = count ? `Please fix ${count} field${count === 1 ? '' : 's'} highlighted above.` : 'All fields are valid. Ready to publish!';
          result.classList.toggle('error-text', count > 0);
          result.classList.toggle('success-text', count === 0);
        });
        actionRow.append(button, result);
        preview.append(actionRow);
      } catch (err) { message(err.message, true); }
    }
  }
  document.querySelectorAll('.studio-tab').forEach(btn=>btn.addEventListener('click',()=>switchTab(btn.dataset.tab)));
  $('#add-field').addEventListener('click',()=>{
    const type=$('#add-type').value;
    let id; do{id=`field${++serial}`;}while(definition.fields.some(f=>f.id===id));
    const field={id,label:'New field',type,required:false,placeholder:'',
      ...(['select','radio'].includes(type)?{options:['Option 1','Option 2']}: {})};
    definition.fields.push(field); selected=id;markDirty();renderVisual();
  });
  $('#apply-json').addEventListener('click',()=>{
    try {definition=FormEngine.parse($('#json-source').value);selected=definition.fields[0]?.id??null;
      jsonBaseline = $('#json-source').value;
      markDirty();switchTab('visual');renderVisual();message('JSON applied to the visual editor.');}
    catch(err){message('JSON error: '+err.message,true);}
  });
  $('#format-json').addEventListener('click',()=>{
    try {$('#json-source').value=JSON.stringify(JSON.parse($('#json-source').value),null,2);}
    catch(err){message('JSON syntax error: '+err.message,true);}
  });
  $('#save-form').addEventListener('click',async()=>{
    try {
      if (!$('#json-panel').classList.contains('hidden')) {
        definition=FormEngine.parse($('#json-source').value);
      }
      FormEngine.parse(definition);
      const req={title:$('#form-title').value.trim(),description:$('#form-description').value,
        definitionJson:JSON.stringify(definition),isPublished:$('#form-published').checked,
        allowMultipleResponses:$('#form-multiple').checked};
      if (req.title.length < 2) throw new Error('Please enter a form title (at least 2 characters).');
      const method=record?'PUT':'POST';
      const result=await window.FormBuilderApi.apiRequest(record?`/api/forms/${record.Id}`:'/api/forms',method,req);
      isDirty = false;
      if (!$('#json-panel').classList.contains('hidden')) jsonBaseline = $('#json-source').value;
      $('#save-status').textContent='SAVED ✓';
      $('#save-status').classList.remove('draft');
      $('#save-status').classList.add('online');
      if (!record) { record={Id:result.value.id}; history.replaceState(null,'',`/studio/editor/${record.Id}`); }
      const shareButton=$('#share-form');
      shareButton.href=`/studio/forms/${record.Id}/share`;
      shareButton.classList.remove('hidden');
      message('Saved successfully. '+(req.isPublished?`Public link: /f/${result.value.slug}`:'This form is a draft.'));
    } catch(err){message(err.message,true);}
  });
  ['form-title','form-description'].forEach(id => $('#'+id).addEventListener('input', markDirty));
  ['form-published','form-multiple'].forEach(id => $('#'+id).addEventListener('change', markDirty));
  $('#json-source').addEventListener('input', () => {
    // Warn when closing the page with an edited, unapplied JSON document.
    if ($('#json-source').value !== jsonBaseline) markDirty();
  });
  renderVisual();
})();
