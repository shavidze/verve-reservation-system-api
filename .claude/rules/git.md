# Git

- Default branch `main`. Work on `feature/<description>` or `fix/<description>` branches.
- Commit messages in English: `type: short imperative description` (or `type(scope): ...`),
  lowercase, no trailing period, about 50 characters. Types: `feat`, `fix`, `refactor`, `docs`,
  `style`, `test`, `chore`. Example: `feat: add waitlist endpoints`.
- One logical change per commit; an EF migration goes in the same commit as the model change
  that produced it.
- Stage specific files. Never commit `bin/`, `obj/`, `.vs/`, `logs/`, or
  `appsettings.*.local.json` (secrets). Never force-push `main`, never `--no-verify`, do not push unless asked.
