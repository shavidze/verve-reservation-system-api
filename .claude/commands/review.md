# /review Command

## აღწერა

კოდის review code-reviewer agent-ის გამოყენებით.

## Steps

1. წაიკითხე ფაილ(ებ)ი რომელიც უნდა შემოწმდეს
2. გაუშვი code-reviewer agent instructions-ის მიხედვით
3. შეამოწმე checklist-ის ყველა პუნქტი
4. აჩვენე review შედეგები

## Usage

```
/review                     # მიმდინარე ფაილის review
/review path/to/file.cs     # კონკრეტული ფაილის review
/review --all               # ყველა შეცვლილი ფაილის review (git diff)
```

## Process

1. **File Detection:**
   - არგუმენტის გარეშე: მიმდინარე ფაილი ან staged changes
   - ფაილის path-ით: კონკრეტული ფაილი
   - `--all`: `git diff --name-only` ყველა შეცვლილი ფაილი

2. **Review Execution:**
   - ჩატვირთე `agents/code-reviewer.md` instructions
   - შეამოწმე checklist-ის ყველა კატეგორია:
     - C# Style
     - Architecture
     - Data Access
     - Error Handling
     - API Response
     - Async/Await
     - Appointment-Specific (თუ relevant)

3. **Output:**
   - Score (1-10)
   - Issues Found (Critical/Warning/Info)
   - Positive Aspects
   - Recommendations
