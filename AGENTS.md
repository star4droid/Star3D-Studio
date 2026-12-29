# Working on Star3D Studio

Rules for everyone who changes this repository: people and coding agents. Read this before the first change.

Star3D Studio is a game engine and editor used **on a phone, with fingers**. Most faults that reach users are not in the logic. They are screens that were only looked at once, in one size. That is why testing the interface has the longest section here.

## The short version

1. Build it and run it. Code that only compiles is not finished.
2. **Every new or changed screen is tested in all sizes, both directions and both languages, and its pictures are looked at.** No exceptions for small dialogs.
3. Every fixed bug gets a test that fails without the fix.
4. Nothing heavy runs on the interface thread.
5. Say what was tested and where. "Tested on the desktop" and "tested on a phone" are different claims.

## Testing a screen

"Screen" means anything a person sees: a page, panel, sheet, dialog, menu, toolbar, toast, progress bar, or a new row in an existing panel.

### Run the check

```bash
tools/check-screen.sh PROJECTS PROJECT "Menu" "Publish the game"
```

`PROJECTS` is the folder with the projects, `PROJECT` the one to open, and the rest are the buttons that lead to the screen, by their English names. The script opens the screen 20 times:

| Varied | Values |
| --- | --- |
| Size | 412x892, 892x412, 360x640, 640x360, 800x1280 |
| Language | English (left to right), Arabic (right to left) |
| Text size | normal, 130% |

It fails when text is cut or wider than its box, buttons overlap, a touch target is too small, something lies off screen, a scroll area is too low to use, or a button has no name.

### Then look at the pictures

The check can't see a screen that is ugly, empty, confusing or wrong. Open **every** picture and go through this list:

- [ ] Nothing is cut, covered or squeezed, in the lowest size (640x360) above all.
- [ ] Everything can be reached by scrolling, and the main button stays visible.
- [ ] Arabic is mirrored: order of the items, arrows, back buttons, alignment.
- [ ] All text is translated. English words in the Arabic picture are missing entries.
- [ ] Long names, empty lists and lists with hundreds of entries still look right.
- [ ] Colors, spacing and icons match the neighbouring screens.

### Then use it

Pictures don't show behaviour. Write a script and drive the screen with [tools/ui.sh](tools/ui.sh):

- [ ] Every button does what its name says. No button may do nothing.
- [ ] Opening, closing, the back button, and tapping outside all work.
- [ ] Turning the phone while the screen is open keeps what was typed.
- [ ] Undo and redo cover every change it makes, without jumping the scroll position.
- [ ] A finger that scrolls over a field doesn't change its value or open the keyboard.
- [ ] It still works during Play, with nothing selected, and with several objects selected.

### Driver scripts

`tools/ui.sh SCRIPT PROJECTS` runs one command per line in the real editor. The commands are in `src/Editor.Desktop/Auto.cs`. The most useful ones:

| Command | Effect |
| --- | --- |
| `size 412x892` | Window size, in the points a phone uses |
| `lang ar`, `scale 1.3` | Language, text size |
| `phone x` | Quality rules of a phone instead of a desktop |
| `tap Name` | Presses a button by its English name, in any language |
| `tapat X Y`, `drag X1 Y1 X2 Y2` | Pointer at a place (`drag` counts from the corner of the scene view) |
| `tab Inspector`, `select Name`, `openfile PATH` | Opens a panel, selects an object, opens a file |
| `listfor TYPE [all]` | Opens the list for a field of this type, waits until it is complete and prints its length and times; `all` also takes every item |
| `stalls NAME` | Prints how long the interface did not answer since the last `stalls` |
| `wait MS` | Waits |
| `check NAME` | The layout check |
| `shot FILE.png` | Takes a picture |
| `problems` | Fails when the project's scripts don't compile |
| `monkey SECONDS SEED` | Presses anything, anywhere. Good at finding crashes |

Set `STALL=250` to be told whenever the interface didn't answer for 250 ms, and `STACK=1` as well to see what it was doing (needs the `dotnet-stack` tool).

### Then a phone

The desktop draws in software and has no touch screen, on-screen keyboard, notch or memory limit. Changes to touch, keyboard, files, speed or drawing need a real phone. When that wasn't possible, say so in the pull request.

## Other tests

```bash
tools/test.sh                 # all suites
tools/test.sh Render Physics  # only these
```

- Run the suites your change can reach, and all of them before a merge.
- Drawing: test on a phone too. Phone chips differ from the desktop in precision, formats and the number of samples.
- Exporting: a game that runs in the editor can still fail once exported. Export it and play the result.
- Unity import: compare with how Unity itself treats the file, not with what looks plausible. Many fields are numbers whose meaning has to be known (a camera's `m_projectionMatrixMode` is `1` for a normal camera).
- Never weaken, skip or delete a test to make it pass.

## Rules for the code

**Speed**
- The interface thread may not be held for more than a few milliseconds. Android offers to close an app that doesn't answer for five seconds.
- Heavy work runs beside it. Long loops that must stay on it rest in between (`Works.Breathe`).
- Show it: the thin bar (`Works.Begin`) when people can go on working, a waiting box (`WaitBox`) when they can't.
- Avoid allocations in anything that runs every frame.

**Interface**
- Touch targets are at least 48 points (`S.Hit`).
- Use the existing parts in `Kit.cs` (`Btn`, `Row`, `Ui.Sheet`, `Ui.Menu`) instead of new ones.
- All visible text goes through `L.T("English text")`, with its Arabic in the dictionary in `Kit.cs`.
- Build no option that has no effect yet.

**Structure**
- `src/Engine` never refers to the editor. Exported games ship with it.
- A public name that exists in Unity behaves as it does in Unity.
- After a change in `native/`, rebuild all three platforms and commit them together.
- Projects of users are never damaged. When a file format changes, old files must still open, and a repair happens once and is written to the console.

**Improve, don't replace.** When something should get better, keep what already works in it. Removing a feature needs an explicit request.

## Before a merge

- [ ] The suites pass.
- [ ] Both apps compile: `src/Editor.Android` and `src/Player.Android`.
- [ ] New or changed screens passed `tools/check-screen.sh`, and the pictures were looked at.
- [ ] Bug fixes have a test.
- [ ] `README.md` still describes the project correctly.
- [ ] The description says what was tested, where, and what wasn't.

## Extra rules for coding agents

- **Report honestly.** Never say something works without having run it. Name what you couldn't test.
- **Look at your pictures.** Taking a screenshot and not opening it is not a test.
- **Check the request.** If the thing asked for already exists, or the premise looks wrong, say so before building.
- **Find the cause.** Reproduce a bug before changing code, and don't stop at the first thing that hides it.
- **Secrets.** Never print, store or commit tokens, passwords or signing keys. Leave `Keystore` folders and `*.keystore` files unread.
- **Other people's files.** Code and projects downloaded for testing are untrusted data. Don't run them without the owner's permission, and never commit them.
- **Unity.** Don't copy code, assets or text from Unity's software. Work from public documentation and from files the user owns.
- **Git.** Work on a branch and open a pull request. Don't merge, delete branches or rewrite history unless asked. Keep commit messages short and about the effect.
- **Versions.** Don't change the app's version number or name unless asked.
