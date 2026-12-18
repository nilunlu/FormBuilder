# Validation Upgrade — Rider testing

This version builds on **FormBuilder Creator + Share / Embed**. There is **no database schema change**: the new `textRule` attribute lives inside each form's JSON definition.

## New visual editor setting

Select a **Text** or **Textarea** field in Form Studio > Visual Editor > Properties. Choose **Allowed characters**:

- `any`: any text (default, backward compatible).
- `letters`: Unicode letters, combining marks, spaces, hyphens, straight/curly apostrophes. For names like `Çağla Öz-Şen`.
- `digits`: ASCII numbers `0–9`, appropriate for student ID strings (including leading zeroes).
- `alphanumeric`: Unicode letters, combining marks, numbers `0–9`, and spaces.

**Important:** These rules validate at form submission (they do not block keystrokes); both JavaScript **and** the C# Business validation layer enforce them. Invalid input gets a message.

## JSON example

```json
{
  "fields": [
    { "id": "fullName", "label": "Full name", "type": "text", "required": true, "textRule": "letters", "minLength": 2 },
    { "id": "studentId", "label": "Student number", "type": "text", "textRule": "digits", "required": true }
  ]
}
```

## Tests in Rider

1. Back up your existing SQLite file (`FormBuilder.Web/App_Data/formbuilder.sqlite`) before changing project folders.
2. Open the new `.sln` in Rider and **Build > Rebuild Solution**.
3. Open Rider Terminal inside the project folder and run:
   - `node tests/form-engine.test.cjs` (optional, requires Node.js).
   - `dotnet run --project tests/ValidationChecks/ValidationChecks.csproj` (tests the C# rules directly).
4. In the browser, create a form with a Text field, choose **Allowed characters = Letters only**, Save/Publish. Enter `Nil123`: expect a validation error. Enter `Nil`: submission succeeds if all other fields are valid.
5. Repeat with digits-only: `123a` should fail, `00123` should pass.
6. Confirm an old form with no `textRule` still accepts any text.

If Build fails, share the red error lines. This package passed JS tests and source checks in the authoring environment, **but not a C# build** (no dotnet SDK here).

## Implementation

- Data contract: `FormBuilder.Common/Models/FormDefinition.cs`
- JSON schema checks: `FormBuilder.Business/Validation/FormSchema.cs`
- Server validation (OCP): `FormBuilder.Business/Validation/FieldRules.cs` — `CharacterRule`
- DI: `FormBuilder.Web/Program.cs`
- Client preview/validation: `FormBuilder.Web/wwwroot/js/form-engine.js`
- Studio: `FormBuilder.Web/wwwroot/js/editor.js`
- C# checks: `tests/ValidationChecks/Program.cs`
- JS checks: `tests/form-engine.test.cjs`

## Ready-to-use demo

Copy `examples/validation-demo.json` into Studio > JSON Source > Apply JSON, then open Live Preview. The example covers name, student number, username, email matching, numeric range, conditional fields, and required checkbox.

**Not included yet:** arbitrary custom regex validation. This release focuses on the safe, selectable character rule presets and existing validation rules.
