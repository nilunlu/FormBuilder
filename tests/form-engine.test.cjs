// Optional JS sanity checks. Requires Node.js, not required to run the web app.
const assert = require('node:assert/strict');
global.window = {};
require('../FormBuilder.Web/wwwroot/js/form-engine.js');
const engine = window.FormEngine;
const model = engine.parse(require('../examples/student-application.json'));
assert.equal(model.fields.length, 6);
assert.equal(engine.visible(model.fields[3], { applicantType: 'Student' }), true);
assert.equal(engine.visible(model.fields[4], { applicantType: 'Student' }), false);
assert.deepEqual(engine.validate(model, {
    fullName: 'Jane', email: 'jane@example.com', applicantType: 'Student', school: 'BU', consent: true
}), {});
assert.ok(engine.validate(model, {
    fullName: '', email: 'bad', applicantType: 'Student', school: '', consent: false
}).fullName);
// Character validation is independent of HTML input type and enforced from JSON.
assert.ok(engine.validate(model, {
  fullName: 'Jane123', email: 'jane@example.com', applicantType: 'Student', school: 'BU', consent: true
}).fullName);
assert.equal(engine.validate(model, {
  fullName: "Çağla Öz-Şen’", email: 'jane@example.com', applicantType: 'Student', school: 'BU', consent: true
}).fullName, undefined);
const characterModel = engine.parse({ fields: [
  { id: 'studentId', label: 'Student ID', type: 'text', textRule: 'digits', required: true },
  { id: 'username', label: 'Username', type: 'text', textRule: 'alphanumeric' },
  { id: 'bio', label: 'Bio', type: 'textarea', textRule: 'any' }
]});
assert.ok(engine.validate(characterModel, { studentId: '12a', username: 'abc', bio: '' }).studentId);
assert.equal(engine.validate(characterModel, { studentId: '123', username: 'Çağla 123', bio: '' }).studentId, undefined);
assert.ok(engine.validate(characterModel, { studentId: '123', username: 'abc@123', bio: '' }).username);
assert.throws(() => engine.parse({ fields: [{ id: 'bad', label: 'Bad', type: 'text', textRule: 'unsupported' }] }));
console.log('JS schema, character rules, and validation tests passed.');
