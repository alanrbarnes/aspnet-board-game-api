# Chapter 6 Exercises: Step-by-Step Guide

This guide walks through each exercise in [Chapter6_excercizes.md](Chapter6_excercizes.md). For each one you get:

- **Concepts:** what you need to understand first
- **Steps:** what to change, in order
- **Code:** a reference solution, hidden in a collapsible block so you can try first
- **Test:** how to check that it works
- **Gotchas:** things that commonly trip people up

> The exercises build on each other (6.3.1 → 6.3.3 → 6.3.4 all touch `DomainDTO` / `DomainsController`), so do them in order.

## Contents

- [Before you start](#before-you-start)
- [6.3.1 Built-in validators](#631-built-in-validators)
- [6.3.2 Custom validators](#632-custom-validators)
- [6.3.3 IValidatableObject](#633-ivalidatableobject)
- [6.3.4 ModelState validation](#634-modelstate-validation)
- [6.3.5 Exception handling](#635-exception-handling)

---

## Before you start

1. **Commit your current work** so you can compare or roll back easily:
   ```
   git add -A
   git commit -m "Chapter 6 before exercises"
   ```
2. **Run the app** and open Swagger UI (`https://localhost:<port>/swagger`). `UseSwagger` is `true` in `appsettings.Development.json`, so it should be available.
3. **How to send a POST in Swagger:** expand `POST /Domains` (or `/Mechanics`) → **Try it out** → edit the JSON body → **Execute**. A body looks like:
   ```json
   { "id": 1, "name": "Strategy" }
   ```

---

## 6.3.1 Built-in validators

**File:** [DTO/DomainDTO.cs](../../../DTO/DomainDTO.cs)

### Concepts

- **Data annotations** are attributes from `System.ComponentModel.DataAnnotations` that describe rules for a property. ASP.NET Core checks them automatically during model binding and records failures in `ModelState`.
- Because the controller has `[ApiController]`, an invalid `ModelState` automatically returns an **HTTP 400** with a `ValidationProblemDetails` body. You don't write any controller code for this exercise.
- The relevant built-in attributes:
  - `[Required]` rejects `null` and (by default) empty strings `""`.
  - `[RegularExpression(pattern)]` rejects values that don't match the pattern. **It treats `null` and `""` as valid**, which is why you need `[Required]` as well.
- Every validation attribute has an `ErrorMessage` property to override the default message.

### Steps

1. Open `DomainDTO.cs`.
2. Work out the regex. "Only upper and lowercase letters, at least one" is:
   ```
   ^[A-Za-z]+$
   ```
   - `^` and `$` anchor the start and end, so the whole string must match (not just part of it).
   - `[A-Za-z]` is one letter.
   - `+` means one or more.
3. Add `[Required]` to `Name`, with the exercise's error message.
4. Add `[RegularExpression]` to `Name`, with the same pattern and error message.

<details>
<summary>Show code</summary>

```csharp
public class DomainDTO
{
    [Required]
    public int Id { get; set; }

    [Required(ErrorMessage = "Value must contain only letters (no spaces, digits, or other chars)")]
    [RegularExpression("^[A-Za-z]+$",
        ErrorMessage = "Value must contain only letters (no spaces, digits, or other chars)")]
    public string? Name { get; set; }
}
```
</details>

### Test

Run the app and `POST /Domains` with each of these bodies:

| Body | Expected |
|---|---|
| `{ "id": 1, "name": "Strategy" }` | `200 OK` |
| `{ "id": 1, "name": "Strategy Games" }` | `400`, with your error message under `errors.Name` |
| `{ "id": 1, "name": "Children's" }` | `400` |
| `{ "id": 1, "name": "101Guides" }` | `400` |
| `{ "id": 1, "name": "" }` | `400` |
| `{ "id": 1 }` (no name) | `400` |

### Gotchas

- Without `[Required]`, `""` and `null` **pass**, because `RegularExpression` skips them.
- Forgetting `^...$` means `"Strategy Games"` matches, because the regex finds "Strategy" inside it.

---

## 6.3.2 Custom validators

**Files:** a new file `Attributes/LettersOnlyAttribute.cs`, plus [DTO/MechanicDTO.cs](../../../DTO/MechanicDTO.cs)

### Concepts

- You already have two custom validators: [SortOrderValidatorAttribute.cs](../../../Attributes/SortOrderValidatorAttribute.cs) and [SortColumnValidatorAttribute.cs](../../../Attributes/SortColumnValidatorAttribute.cs). **Use them as your template.** The pattern is:
  1. Inherit from `ValidationAttribute`.
  2. Pass the default error message to `base(...)` in the constructor.
  3. Override `IsValid(object? value, ValidationContext validationContext)`.
  4. Return `ValidationResult.Success` or `new ValidationResult(ErrorMessageString)`.
- **Naming:** a class called `LettersOnlyAttribute` can be used as `[LettersOnly]`. C# drops the `Attribute` suffix for you.
- **Named parameters:** a public property such as `public bool UseRegex { get; set; }` can be set when you apply the attribute: `[LettersOnly(UseRegex = true)]`.
- **Two ways to check "letters only":**
  - Regex: `Regex.IsMatch(str, "^[A-Za-z]+$")` (needs `using System.Text.RegularExpressions;`)
  - String manipulation: `str.All(char.IsAsciiLetter)`. LINQ `All` checks every character, and `char.IsAsciiLetter` (available in .NET 7+, and you're on .NET 8) is true only for `A–Z` and `a–z`.

### Steps

1. Create `Attributes/LettersOnlyAttribute.cs` in the `MyBGList.Attributes` namespace.
2. Declare `public class LettersOnlyAttribute : ValidationAttribute`.
3. Add the property `public bool UseRegex { get; set; } = false;`.
4. Add a constructor that passes the error message to `base(...)`.
5. Override `IsValid`:
   1. Cast `value` to `string?` (`var strValue = value as string;`).
   2. If it's null or empty, it's invalid.
   3. If `UseRegex` is true, check with the regex. Otherwise check with `All(char.IsAsciiLetter)`.
   4. Return success or an error to match.
6. In `MechanicDTO.cs`, add `using MyBGList.Attributes;` and put `[LettersOnly]` on `Name`.

<details>
<summary>Show code: LettersOnlyAttribute.cs</summary>

```csharp
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace MyBGList.Attributes
{
    public class LettersOnlyAttribute : ValidationAttribute
    {
        public bool UseRegex { get; set; } = false;

        public LettersOnlyAttribute()
            : base("Value must contain only letters (no spaces, digits, or other chars)") { }

        protected override ValidationResult? IsValid(
            object? value, ValidationContext validationContext)
        {
            var strValue = value as string;

            if (!string.IsNullOrEmpty(strValue))
            {
                bool isValid = UseRegex
                    ? Regex.IsMatch(strValue, "^[A-Za-z]+$")
                    : strValue.All(char.IsAsciiLetter);

                if (isValid)
                    return ValidationResult.Success;
            }

            return new ValidationResult(ErrorMessageString);
        }
    }
}
```
</details>

<details>
<summary>Show code: MechanicDTO.cs</summary>

```csharp
using MyBGList.Attributes;
using System.ComponentModel.DataAnnotations;

namespace MyBGList.DTO
{
    public class MechanicDTO
    {
        [Required]
        public int Id { get; set; }

        [LettersOnly]                    // string manipulation
        // [LettersOnly(UseRegex = true)] // regex
        public string? Name { get; set; }
    }
}
```
</details>

### Test

1. With `[LettersOnly]`, run the same table of bodies as in 6.3.1 against `POST /Mechanics`.
2. Stop the app, switch to `[LettersOnly(UseRegex = true)]`, run it again, and repeat. You should get identical results.
3. **Optional:** set a breakpoint inside `IsValid` to confirm which branch runs each time.

### Gotchas

- You **don't** need `[Required]` here, because your `IsValid` already treats null/empty as invalid. (Unlike `RegularExpression`, your custom attribute still runs when the value is `null`.)
- `char.IsLetter` would also accept accented letters such as `é`. That's why `IsAsciiLetter` matches the spec more precisely.

---

## 6.3.3 IValidatableObject

**File:** [DTO/DomainDTO.cs](../../../DTO/DomainDTO.cs)

### Concepts

- Attributes validate **one property at a time**. When a rule involves **several properties together** ("Id is 3 OR Name is Wargames"), implement `IValidatableObject` on the class instead.
- The interface has one method:
  ```csharp
  IEnumerable<ValidationResult> Validate(ValidationContext validationContext);
  ```
  Return nothing if the object is valid, and one or more `ValidationResult`s if it isn't.
- You've seen this already: [RequestDTO.cs](../../../DTO/RequestDTO.cs) implements it.
- `yield return` is the easiest way to produce an `IEnumerable`, because you only "return" the errors you find.
- **Order matters:** ASP.NET Core runs `Validate()` **only if all property attributes passed**. So with the 6.3.1 attributes in place, a body like `{ "id": 5, "name": "Strategy Games" }` reports only the letters-only error, not the Domain error.

### Steps

1. Make `DomainDTO` implement the interface: `public class DomainDTO : IValidatableObject`.
2. Add the `Validate` method.
3. Inside it, check `Id != 3 && Name != "Wargames"`. If true, `yield return` a `ValidationResult` with the exercise's message.
4. Keep the 6.3.1 attributes on `Name`.

<details>
<summary>Show code</summary>

```csharp
public class DomainDTO : IValidatableObject
{
    [Required]
    public int Id { get; set; }

    [Required(ErrorMessage = "Value must contain only letters (no spaces, digits, or other chars)")]
    [RegularExpression("^[A-Za-z]+$",
        ErrorMessage = "Value must contain only letters (no spaces, digits, or other chars)")]
    public string? Name { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Id != 3 && Name != "Wargames")
        {
            yield return new ValidationResult(
                "Id and/or Name values must match an allowed Domain.");
        }
    }
}
```

**Optional:** pass member names so the error shows up under those keys in the response:
```csharp
yield return new ValidationResult(
    "Id and/or Name values must match an allowed Domain.",
    new[] { nameof(Id), nameof(Name) });
```
</details>

### Test

`POST /Domains`:

| Body | Expected |
|---|---|
| `{ "id": 3, "name": "Strategy" }` | `200`: Id matches |
| `{ "id": 5, "name": "Wargames" }` | `200`: Name matches |
| `{ "id": 5, "name": "Strategy" }` | `400`, with the "must match an allowed Domain" message |
| `{ "id": 5, "name": "Strategy Games" }` | `400`, with the **letters-only** message (Validate doesn't run) |

### Gotchas

- `DomainDTO` is also used as the `T` in `RequestDTO<DomainDTO>` for `GET /Domains`. That's fine: it's only used there to look up column names, and is never instantiated or validated, so the GET isn't affected.

---

## 6.3.4 ModelState validation

**File:** [Controllers/DomainsController.cs](../../../Controllers/DomainsController.cs)

### Concepts

- `[ApiController]` adds a filter that returns 400 automatically when `ModelState` is invalid. Your [ManualValidationFilterAttribute.cs](../../../Attributes/ManualValidationFilterAttribute.cs) **removes that filter** for one action, so **you** decide what to return.
- **You already did this** in `DomainsController.Get`. It uses `[ManualValidationFilter]`, checks `ModelState.IsValid`, builds a `ValidationProblemDetails`, and returns 501 or 400. The Post version follows the same pattern, just with different conditions.
- To return different status codes, the action's return type must change from `Task<RestDTO<Domain?>>` to `Task<ActionResult<RestDTO<Domain?>>>`. `ActionResult<T>` lets you return **either** the data **or** an error result.
- There's no `Forbid()` helper that takes a body (`Forbid()` is about authentication), so return a 403 with `new ObjectResult(details) { StatusCode = StatusCodes.Status403Forbidden }`.

### Steps

1. Add `[ManualValidationFilter]` above the `Post` method.
2. Change the return type to `Task<ActionResult<RestDTO<Domain?>>>`.
3. At the top of the method, add `if (!ModelState.IsValid) { ... }`.
4. Inside it:
   1. Create `var details = new ValidationProblemDetails(ModelState);`.
   2. Add the `traceId` extension (copy it from `Get`).
   3. If `model.Id != 3 && model.Name != "Wargames"`, set `Type`/`Status` for 403 and return an `ObjectResult` with `StatusCode = 403`.
   4. Otherwise, set `Type`/`Status` for 400 and return `new BadRequestObjectResult(details)`.
5. Leave the rest of the method unchanged. Returning a `RestDTO<Domain?>` still compiles, because it's implicitly converted to `ActionResult<...>`.

<details>
<summary>Show code</summary>

```csharp
[HttpPost(Name = "UpdateDomain")]
[ResponseCache(NoStore = true)]
[ManualValidationFilter]
public async Task<ActionResult<RestDTO<Domain?>>> Post(DomainDTO model)
{
    if (!ModelState.IsValid)
    {
        var details = new ValidationProblemDetails(ModelState);
        details.Extensions["traceId"] =
            Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        if (model.Id != 3 && model.Name != "Wargames")
        {
            details.Type = "https://tools.ietf.org/html/rfc7231#section-6.5.3";
            details.Status = StatusCodes.Status403Forbidden;
            return new ObjectResult(details)
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
        else
        {
            details.Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1";
            details.Status = StatusCodes.Status400BadRequest;
            return new BadRequestObjectResult(details);
        }
    }

    var domain = await _context.Domains
        .Where(b => b.Id == model.Id)
        .FirstOrDefaultAsync();
    // ... rest of the existing method unchanged ...
}
```
</details>

### Test

| Body | Expected |
|---|---|
| `{ "id": 3, "name": "Strategy" }` | `200` |
| `{ "id": 5, "name": "Strategy" }` | `403` |
| `{ "id": 3, "name": "Strategy Games" }` | `400`: Id is OK, but the name fails letters-only |

### Gotchas

- **Design question to think about:** `{ "id": 5, "name": "Strategy Games" }` returns **403** with the code above, because it checks the model values directly. But the actual ModelState error is the letters-only one, since `Validate()` never ran. If you want 403 **only** when the Domain rule itself failed, check the error message in ModelState instead:
  ```csharp
  bool domainRuleFailed = ModelState.Values
      .SelectMany(v => v.Errors)
      .Any(e => e.ErrorMessage == "Id and/or Name values must match an allowed Domain.");
  ```
  Either approach is defensible. Choose one and know why.
- If you forget to change the return type, `return new ObjectResult(...)` won't compile.

---

## 6.3.5 Exception handling

**File:** [Program.cs](../../../Program.cs)

### Concepts

- `app.UseExceptionHandler("/error")` catches any unhandled exception and re-runs the request against your `/error` endpoint.
- Inside `/error`, `context.Features.Get<IExceptionHandlerPathFeature>()?.Error` is **the exception that was thrown**. You can check its type.
- A C# **switch expression with type patterns** is a neat way to map types to values:
  ```csharp
  var status = error switch
  {
      NotImplementedException => 501,
      TimeoutException        => 504,
      _                       => 500
  };
  ```
- `Results.Problem(details)` uses `details.Status` as the HTTP status code, so setting `details.Status` is enough.

### Steps

1. In the `/error` `MapGet`, store the exception: `var error = exceptionHandler?.Error;`.
2. Replace the hard-coded `details.Type` and `details.Status` lines with a `switch` on the exception type. Set both `Status` and a matching `Type`:

   | Exception | Status | Type URL |
   |---|---|---|
   | `NotImplementedException` | `501` | `...rfc7231#section-6.6.2` |
   | `TimeoutException` | `504` | `...rfc7231#section-6.6.5` |
   | anything else | `500` | `...rfc7231#section-6.6.1` |

3. Below the existing `/error/test` endpoint, add two new `MapGet`s:
   - `/error/test/501` throws `new NotImplementedException("test 501")`
   - `/error/test/504` throws `new TimeoutException("test 504")`

   Copy the `[EnableCors]` and `[ResponseCache]` attributes from `/error/test`.

<details>
<summary>Show code: /error endpoint</summary>

```csharp
app.MapGet("/error",
    [EnableCors("AnyOrigin")]
    [ResponseCache(NoStore = true)]
    (HttpContext context) =>
    {
        var exceptionHandler = context.Features
            .Get<IExceptionHandlerPathFeature>();
        var error = exceptionHandler?.Error;

        var details = new ProblemDetails();
        details.Detail = error?.Message;
        details.Extensions["traceId"] =
            System.Diagnostics.Activity.Current?.Id
              ?? context.TraceIdentifier;

        switch (error)
        {
            case NotImplementedException:
                details.Type = "https://tools.ietf.org/html/rfc7231#section-6.6.2";
                details.Status = StatusCodes.Status501NotImplemented;
                break;
            case TimeoutException:
                details.Type = "https://tools.ietf.org/html/rfc7231#section-6.6.5";
                details.Status = StatusCodes.Status504GatewayTimeout;
                break;
            default:
                details.Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1";
                details.Status = StatusCodes.Status500InternalServerError;
                break;
        }

        app.Logger.LogError(CustomLogEvents.Error_Get, error,
            "An unhandled exception occurred.");
        return Results.Problem(details);
    });
```
</details>

<details>
<summary>Show code: test endpoints</summary>

```csharp
app.MapGet("/error/test/501",
    [EnableCors("AnyOrigin")]
    [ResponseCache(NoStore = true)] () =>
    { throw new NotImplementedException("test 501"); });

app.MapGet("/error/test/504",
    [EnableCors("AnyOrigin")]
    [ResponseCache(NoStore = true)] () =>
    { throw new TimeoutException("test 504"); });
```
</details>

### Test

> ⚠️ **Important:** `appsettings.Development.json` has `"UseDeveloperExceptionPage": true`. In that mode `Program.cs` uses `UseDeveloperExceptionPage()` **instead of** `UseExceptionHandler("/error")`, so your `/error` code never runs and you'll see the developer error page.
> To test, temporarily set `"UseDeveloperExceptionPage": false` in `appsettings.Development.json` (and set it back afterwards), or run with a non-Development profile.

Then browse to each URL:

| URL | Expected |
|---|---|
| `/error/test/501` | `501`, with a ProblemDetails JSON body |
| `/error/test/504` | `504` |
| `/error/test` | `500` (the existing test, which throws a plain `Exception`) |

### Gotchas

- `/error/test` and `/error/test/501` are different routes, so there's no conflict.
- Put the more specific `case`s before `default`. A `switch` statement won't compile with an unreachable case, but a chain of `if`/`else if` checks would silently pick the wrong branch if you checked `Exception` first.

---

## When you're done

- Compare your solution with the book's `/Chapter_06/Exercises/` folder on GitHub.
- Commit: `git commit -am "Chapter 6 exercises"`.
