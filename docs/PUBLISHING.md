# Publishing to GitHub

This folder is already a clean repository. It contains **no build output, no `.exe`, no settings, and no release zip** — those belong in GitHub Releases.

## 1. Create the repository

On GitHub: **New repository** → name it `PawPilot` → do **not** initialize with a README, `.gitignore` or license (this repo already has them).

## 2. Push this folder

From the repository root (the folder containing `README.md`):

```powershell
git remote add origin https://github.com/<YOUR_GITHUB_USERNAME>/PawPilot.git
git push -u origin main
```

If your default branch is `master`, run `git branch -M main` first.

If you downloaded `PawPilot-GitHub-upload.zip` and extracted it, there is no `.git` folder inside. Initialize one first:

```powershell
git init -b main
git add .
git commit -m "feat: PawPilot 1.4.0 desktop pet"
git remote add origin https://github.com/<YOUR_GITHUB_USERNAME>/PawPilot.git
git push -u origin main
```

## 3. Replace the placeholder links

In `README.md`, replace every `<YOUR_GITHUB_USERNAME>` with your GitHub username, then commit:

```powershell
git add README.md
git commit -m "docs: set repository links"
git push
```

## 4. Build release binaries

From the repository root:

```powershell
pwsh ./scripts/build.ps1
```

This writes:

- `artifacts/lite/PawPilot.exe` — framework-dependent, around 450 KB
- `artifacts/portable/PawPilot.exe` — self-contained, around 66 MB

Rename them for the release:

```text
PawPilot-1.4.0-win-x64-lite.exe
PawPilot-1.4.0-win-x64-portable.exe
```

## 5. Create the GitHub Release

1. Open the repository → **Releases** → **Draft a new release**
2. Tag: `v1.4.0`, title: `PawPilot 1.4.0`
3. Paste the `1.4.0` section from `CHANGELOG.md`
4. Attach:
   - `PawPilot-1.4.0-win-x64-lite.exe`
   - `PawPilot-1.4.0-win-x64-portable.exe`
   - `PawPilot-1.4.0.zip` (optional full package with previews and launcher)
5. Publish the release.

GitHub Actions also produces a `PawPilot-win-x64-lite` artifact on every push, but the Release attachments are what users download.

## License and attribution

The repository is MIT licensed. Keep `LICENSE`, the credits in `README.md`, and the link back to this repository when publishing a fork.
