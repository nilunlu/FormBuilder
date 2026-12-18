using System.Text.Json;
using FormBuilder.Business.Validation;

var tests = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception($"FAIL: {label}");
    Console.WriteLine($"PASS: {label}");
    tests++;
}

const string formJson = """
{
  "fields": [
    {"id":"name","label":"Full name","type":"text","required":true,"textRule":"letters","minLength":2},
    {"id":"studentId","label":"Student ID","type":"text","required":true,"textRule":"digits"},
    {"id":"username","label":"Username","type":"text","textRule":"alphanumeric"},
    {"id":"kind","label":"Kind","type":"select","required":true,"options":["Student","Other"]},
    {"id":"school","label":"School","type":"text","required":true,
     "visibleWhen":{"field":"kind","equals":"Student"}},
    {"id":"email","label":"Email","type":"email","required":true},
    {"id":"confirmation","label":"Confirm email","type":"text","equalsField":"email"}
  ]
}
""";
Check(FormSchema.TryRead(formJson, out var schema, out _), "Valid JSON schema");
var rules = new IFieldRule[]
{
    new RequiredRule(), new EmailRule(), new LengthRule(), new NumberRule(),
    new DateRule(), new OptionsRule(), new CheckboxRule(), new MatchRule(), new CharacterRule()
};
var validator = new FormResponseValidator(rules);

Dictionary<string, JsonElement> Payload(string name = "Ayşe Yılmaz", string id = "1234", string username = "Ayşe 23",
    string kind = "Student", string school = "ODTÜ", string email = "user@example.com", string confirmation = "user@example.com") =>
    JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(new
    { name, studentId = id, username, kind, school, email, confirmation }))!;

Dictionary<string, string> Validate(Dictionary<string, JsonElement> payload) =>
    validator.Validate(schema, payload, out _);

Check(Validate(Payload()).Count == 0, "Valid Unicode / Turkish name accepted");
Check(Validate(Payload(name: "Alice123")).ContainsKey("name"), "Name with numbers blocked by backend");
Check(Validate(Payload(name: "" )).ContainsKey("name"), "Required name enforced");
Check(Validate(Payload(id: "12X")).ContainsKey("studentId"), "Digits-only field enforced");
Check(Validate(Payload(username: "abc@123")).ContainsKey("username"), "Alphanumeric field enforced");
Check(Validate(Payload(kind: "Invalid")).ContainsKey("kind"), "Select option enforced");
Check(Validate(Payload(email: "broken-email")).ContainsKey("email"), "Email rule enforced");
Check(Validate(Payload(confirmation: "other@example.com")).ContainsKey("confirmation"), "Comparison rule enforced");
Check(Validate(Payload(kind: "Other", school: "")).Count == 0, "Hidden required field skipped");
Check(Validate(Payload(kind: "Student", school: "")).ContainsKey("school"), "Visible required field checked");
Check(!FormSchema.TryRead("{\"fields\":[{\"id\":\"x\",\"label\":\"X\",\"type\":\"text\",\"textRule\":\"wrong\"}]}", out _, out _),
      "Invalid text rule rejected by schema");
Console.WriteLine($"\nAll {tests} backend validation checks passed.");
