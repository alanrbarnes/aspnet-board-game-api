# 6.3 Exercises

It's time to challenge ourselves with the usual list of hypothetical task assignments given by our product owner.

> **Solutions:** Available on GitHub in the `/Chapter_06/Exercises/` folder. To test them, replace the relevant files in your MyBGList project with those in that folder, and run the app.

---

## 6.3.1 Built-in validators

**Goal:** Add a built-in validator to the `Name` property of `DomainDTO`.

**Rules:** The value is valid only if it:
- is not `null`
- is not empty
- contains only uppercase and lowercase letters (no digits, spaces, or other characters)

| Valid ✅ | Invalid ❌ |
|---|---|
| `"Strategy"` | `"Strategy Games"` |
| `"Family"` | `"Children's"` |
| `"Abstract"` | `"101Guides"` |
| | `""` |
| | `null` |

**Error message:**
```
Value must contain only letters (no spaces, digits, or other chars)
```

**Test with:** `DomainsController.Post` (accepts a `DomainDTO` parameter).

---

## 6.3.2 Custom validators

**Goal:** Create a `[LettersOnly]` validator attribute that meets the same specifications as [6.3.1](#631-built-in-validators), including the error message.

**Requirements:**
- Add a custom `UseRegex` parameter (default: `false`).
  - `UseRegex = true` → check the value with **regular expressions**
  - `UseRegex = false` → check the value with **string manipulation**
- Apply the attribute to the `Name` property of `MechanicDTO`.

**Test with:** `MechanicsController.Post`. Test **both** `UseRegex` values.

---

## 6.3.3 IValidatableObject

**Goal:** Implement the `IValidatableObject` interface on `DomainDTO`.

**Rules:** In the `Validate` method, the model is valid only if:
- `Id == 3`, **or**
- `Name == "Wargames"`

**Error message:**
```
Id and/or Name values must match an allowed Domain.
```

**Test with:** `DomainsController.Post` (accepts a `DomainDTO` parameter).

---

## 6.3.4 ModelState validation

**Goal:** Apply the `[ManualValidationFilter]` attribute to `DomainsController.Post` to disable the automatic `ModelState` validation performed by `[ApiController]`. Then implement manual `ModelState` validation.

**When `ModelState` is invalid, return:**

| Status code | Condition |
|---|---|
| `403 Forbidden` | `Id` isn't equal to `3` **and** `Name` isn't equal to `"Wargames"` |
| `400 Bad Request` | Any other reason |

**When `ModelState` is valid:** process the HTTP request as normal.

---

## 6.3.5 Exception handling

**Goal:** Modify the current `/error` endpoint to return a status code that depends on the type of exception thrown.

| Exception type | Status code |
|---|---|
| `NotImplementedException` | `501 Not Implemented` |
| `TimeoutException` | `504 Gateway Timeout` |
| Any other exception | `500 Internal Server Error` |

**Testing:** Create two new `MapGet` methods using Minimal API, each throwing an exception of the matching type:

| Route | Expected status |
|---|---|
| `/error/test/501` | `501 Not Implemented` |
| `/error/test/504` | `504 Gateway Timeout` |
