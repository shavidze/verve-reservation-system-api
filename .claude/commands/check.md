# /check Command

## აღწერა

Build + warnings check ერთი ბრძანებით.

## Steps

1. გაუშვი `dotnet build` solution-ის root-იდან
2. შეამოწმე build output warnings და errors
3. თუ build წარმატებულია, აჩვენე მოკლე შეჯამება
4. თუ build ჩავარდა, აჩვენე პრობლემის სია ფაილის სახელით და ხაზის ნომრით

## Command

```bash
# $ARGUMENTS ცარიელია: მთელი solution
# $ARGUMENTS = პროექტის path: მხოლოდ ეს პროექტი
dotnet build $ARGUMENTS 2>&1
```

## Expected Output Analysis

- **Build succeeded** - ყველაფერი კარგადაა
- **Warning CS****  - გააანალიზე და აჩვენე რას ნიშნავს
- **Error CS**** - critical, უნდა გამოსწორდეს
- **0 Warning(s)** - იდეალური
- **0 Error(s)** - აუცილებელი

## Output Format

```
## Build Result: [SUCCESS/FAILED]

### Errors (N):
- CS1234: Description - File.cs:42

### Warnings (N):
- CS0168: Description - File.cs:15

### Summary:
Build [succeeded/failed] with N error(s) and N warning(s).
```
