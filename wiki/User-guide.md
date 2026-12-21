# User guide

## The window
- **Top:** the tabs, the **+** and the **⌄** arrow to open new ones; on the right **🔍 Find**, **🖨** (print), **★ Favorites**, **✦ Assistant** and the **⋯** menu.
- **Center:** the terminal of the active tab.
- **Below the terminal:** the favorites that fit the tab's shell (see [Favorites](#favorites)).
- **Right:** the assistant panel; show and hide it with **✦ Assistant** or **Ctrl+Shift+A**. Drag the border between terminal and panel to resize.

## Tabs
- **+** (or **Ctrl+Shift+T**, or double-click the empty part of the bar): new tab with the default shell, in the folder of the active tab.
- **⌄** next to the +: new tab choosing the shell: PowerShell, Windows PowerShell, Command Prompt, WSL (Linux), Git Bash, Lisp. Only installed shells appear.
- **⋯ → Default shell**: which shell the + opens.
- **Ctrl+Tab / Ctrl+Shift+Tab**: next / previous tab. Drag a tab to reorder.
- **×**, middle click or **Ctrl+Shift+W**: closes the tab. Typing `exit` in the shell closes the tab; if the program ends with an error the tab stays open: **Enter** restarts it.
- **Rename:** double-click the tab name (or right click → *Rename...*), type the name and press **Enter**; **Esc** cancels. Your own name stays fixed, is remembered when you reopen the app and can be used with the assistant (*"look at the server tab"*). Clear it to go back to the automatic name.
- **Right-click a tab:** *Rename...*, *Duplicate tab* (same shell and folder), *Restart*, *Close*, *Close other tabs*, *Close tabs to the right*, *Copy folder path*, *Open folder in File Explorer*.
- Unless you rename it, the tab name is the shell and the current folder (`PowerShell · project`), or the title set by the program (in WSL for example `user@pc: ~/folder`). Hover to see the full path.
- **Many tabs:** when they don't all fit, scroll them with the mouse wheel or the touchpad (also sideways) over the bar; the edge fades where more tabs are hidden, and the **≡** button on the right lists them all.
- The green line under the name means the assistant is answering for that tab.
- When you close CorbolPrompt the tabs are remembered: they come back when you reopen it, each in its folder (running commands do not).

## Tabs side by side
The **▦** button in the top bar (or **Ctrl+Shift+G**, or **⋯ → Show all tabs side by side**) shows all tabs together, in a grid of panes: 2 side by side, 4 in 2×2, and so on (the last row may have wider panes).
- **Drag the borders between panes** to resize them; each shell gets the new size.
- Each pane has a bar with its name at the top: the **green** one is the active tab, which the assistant and favorites work on. Click a pane to make it active; double-click the bar to rename, right-click for the tab menu.
- New tabs join the grid, closed ones leave it. Press **▦** again to go back to one tab at a time; the choice is remembered.

### Typing in all tabs
With the tabs side by side the **⇶** button appears (also **Ctrl+Shift+B** or **⋯ → Type in all tiled tabs**): what you type or paste in the active tab goes **to all tabs at once**, so you can run the same command in several folders or shells. The pane bars turn **orange** with the ⇶ sign while it is on; press ⇶ again to turn it off. Assistant commands and favorites you run go to all of them too. It is not remembered: it always starts off.

## The terminal
It is a real terminal, like Windows Terminal: the shells run in the Windows virtual console (ConPTY). Colors (16, 256 and 24-bit), full-screen programs like `vi`, `less`, `htop` or `edit`, accented characters and emoji all work.

| Action | How |
|---|---|
| Select | drag with the mouse; double-click selects a word (a whole path); Shift+click extends |
| Copy | **Ctrl+C** with text selected, **Ctrl+Shift+C**, or right click → *Copy*. Without a selection Ctrl+C interrupts the command, as usual |
| Paste | **Ctrl+V**, **Ctrl+Shift+V** or right click → *Paste* |
| Scroll the history | mouse wheel, scrollbar on the right, **Shift+PgUp / PgDn**; typing goes back to the bottom |
| Text size | **Ctrl++ / Ctrl+- / Ctrl+0** or Ctrl+wheel; also from the ⋯ menu |
| Clear the history | right click → *Clear the screen history* |
| Find text | **Ctrl+Shift+F** (see below) |
| Save the tab's conversation | **Ctrl+Shift+S**, right click (also on the tab itself) or **⋯ → Save the conversation...** (see below) |
| Print | **🖨** button, right click or **⋯ → Print...** (see below) |
| Open an address or a file | **Ctrl+click** (see below) |

Programs that handle the mouse (Claude Code in full screen, htop, vim with `mouse=a`) receive the wheel and scroll their own content; **Shift+wheel** scrolls the screen history instead, if there is any. In other full-screen programs (less, man) the wheel sends the up and down arrows.

### Finding text
The **🔍 Find** button in the top bar, **Ctrl+Shift+F** (or right click → *Find in text...*) opens a bar above the terminal; selected text becomes the search. As you type, every match on the screen and in the history is colored, the current one in orange, with the count next to it (*3 of 12*).
- **Enter** or **↑** goes to the previous result (higher up), **Shift+Enter** or **↓** to the next; **F3 / Shift+F3** do the same from the terminal too.
- **Aa** matches case.
- **Esc** or **✕** closes the bar. The search follows the active tab and updates with new output.

### Moving the cursor with the mouse
A **click** in the text you are typing moves the cursor there, even when the command wraps over several lines. A click past the end goes to the end, one on the prompt to the beginning. It works in PowerShell, Command Prompt, Git Bash and WSL, Lisp, WebLince and Claude Code's input box. Dragging still selects, and a double click selects a word. On output already written, or while a command is running, a click moves nothing. Programs that use the mouse themselves (full-screen Claude Code, `vim` with `mouse=a`, `htop`) receive the click.

### Printing
The **🖨** button in the top bar, right click → *Print...* or **⋯ → Print...** prints the **selected text**, if any, otherwise **the whole text of the tab** (including the history further up). First you choose the printer in the Windows dialog (also *Microsoft Print to PDF* to make a PDF). The text is fixed-width and lines that are too long wrap; each page has the tab name and the date at the top and the page number at the bottom.

### Saving the conversation
**Ctrl+Shift+S**, right click in the terminal or on the tab itself → *Save the conversation...*, or **⋯ → Save the conversation...** puts the whole tab in a file, which then opens by itself:
- **Web page** (`.html`): real tables, lists, headings, code and colors. It opens in the browser, where you can print it, save it as PDF and copy the tables into CorbolCalc or Excel.
- **Markdown** (`.md`): the text of the answers as it was written, tables included. It opens in CorbolPad, if installed.

The file contains:
- the tab's **Claude Code** conversations: your questions and the complete answers, including what is no longer on screen. They are read from the files Claude Code keeps on the PC, so the tables are the original ones, not those cut to the window width. Reasoning and tool output are left out;
- the conversation with the **assistant** in the panel, from its start or from the last click on *New chat*;
- the **terminal screen** with its colors (always in the web page; in Markdown only when there is no Claude Code).

For Claude Code, the app finds the conversation open at that moment and the closed ones whose `claude --resume` line with the code is still on screen. For the others, and for Claude Code inside WSL, you get what is on screen. The file contains everything that was written, including personal data: check it before sending it to anyone.

### Clickable links and paths
Hovering a **web address** (`https://...`, `www....`) or a **path** that exists (`C:\folder\file.txt`, a quoted path even with spaces, or the name of a file or folder in the current folder, for example in a `dir` listing) underlines it; **Ctrl+click** opens it:
- addresses in the browser;
- folders in File Explorer;
- files with their program. Programs and scripts (`.exe`, `.bat`, `.ps1`...) are **not started**: File Explorer opens with the file selected.

`file.cs:12` (the compiler error format) opens the file. Right-click a link: *Open*, *Copy link / path*, *Show in File Explorer*.

### Failed commands
In PowerShell, Command Prompt and Lisp the terminal knows where each command starts and ends. When a command **fails** (in PowerShell and Lisp), a **red mark** appears in the left margin along its lines and the **✦ Explain the error** button appears at the bottom right:
- the button (or a click on the red mark, or right click → *Explain this command's error*) sends the assistant the command, its exit code and, if you allow sending the lines of the terminal, its output; it explains what went wrong and suggests the corrected command as a ▶ button;
- the button disappears with the next command; the red marks stay while the lines are in the history.

Command Prompt does not report the exit code, so there are no red marks there; nor in WSL and Git Bash.

### Moving between commands
**Ctrl+Shift+↑** brings the previous command to the top of the screen, **Ctrl+Shift+↓** the next one (a light blue mark in the margin shows where you are); handy with long output. Right-click a command's lines: **Copy the command** and **Copy the command's output** (only its output, without the prompt).

### Files changed by commands and Undo
In PowerShell, Command Prompt and Lisp, CorbolPrompt watches which files each command changes in the **current folder** and shows it to the right of the command: **± 3 files**. The colour tells what happened: **green** only new files, **red** some files deleted, **yellow** files modified or renamed. Hover over it to see the list.

A click on the label (or right-click the command → *What this command changed...*, or **Ctrl+Shift+Z** for the tab's last command) opens the changes window:
- the list of files: `+` created, `~` modified, `−` deleted, `→` renamed or moved, with the sizes before and after;
- **↶ Undo** puts the ticked files back as they were: modified and deleted files come back with their old content and date, files created by the command go to the **Recycle Bin**, renamed files get their old name back. Untick the ones to leave as they are;
- **↷ Redo** puts the files back as the command left them: the Undo itself can be undone. In the terminal the label becomes **↶ undone**;
- **Differences** (or double click) shows the changed lines of a text file: in red as it was, in green as it is;
- **Show in File Explorer**.

If a file was **changed again after the command** (by you, another command or a program), Undo asks before touching it; the current version is saved and ↷ Redo brings it back.

How it works: while you are at the prompt CorbolPrompt keeps a **backup copy** of the current folder, updated when files change, in `%LOCALAPPDATA%\CorbolPrompt\undo` (each content stored once). On Enter it remembers how the folder was, and when the command ends it compares.

Good to know:
- only the **current folder** and its subfolders are protected: a command that changes files elsewhere (`del C:\other\x.txt`) is not seen;
- up to **20,000 files** and **500 MB** per folder; a file larger than **50 MB** is shown but cannot be put back (renaming it can still be undone). In the window, files that cannot be undone are grey, with the reason;
- `.git` and `node_modules` are not copied: if they change a single line appears, *folder excluded*. `AppData` folders are ignored; a drive root (`C:\`) and the Windows folder are not watched;
- everything that changes in the folder while the command runs is shown, even if another program changed it (an editor that autosaves);
- right after entering a large folder the copy may not be ready yet: the window says so and those files cannot be undone;
- it does not undo what is not in files: registry, installed programs, network, databases;
- copies are kept **7 days**, **2 GB** at most in total; they are cleaned up at startup.

Turn it off from **⋯ → Show files changed by commands (Undo)**. The limits can be changed in `settings.txt`: `undo.max.files`, `undo.max.folder.mb`, `undo.max.file.mb`, `undo.store.mb`, `undo.days`.

### Output as a table
Any output in columns becomes a **table** you can sort, filter, copy to Excel and chart, without running the command again. When the mouse is over a command whose output looks like a table, **⊞ table** appears on the right: click it to open the table. The same from right-clicking the command → **⊞ Open the output as a table** (always there, even when the ⊞ does not appear) or with **Ctrl+Shift+D** for the tab's last command.

What it recognizes: PowerShell tables (`Get-ChildItem`, also `-Recurse`: the folders become a column; `Get-Process`, `Get-Service`, `Format-Table`), `Format-List` lists and lists like `ipconfig` («Name . . . : value»), JSON (`ConvertTo-Json`), CSV and TSV, cmd's `dir` (also `dir /s`), `tasklist`, `netstat`, `docker ps` and aligned columns in general. If it finds no columns, it shows one line of text per row. It also recognizes each column's **type**: numbers (with a comma or a dot as decimal separator), sizes (`6,384 K`, `1.5 GB`), percentages, dates.

The window (it opens separately: the terminal stays free, and you can open more than one):
- **click a header** to sort by type: numbers as numbers, sizes in bytes, dates as dates; empty cells stay at the bottom. Right-click a header: *Sort ascending / descending*, *Output order*, *Rename the column...*, *Hide the column*, *Show all columns*. Drag columns to move them;
- **Filter**: the rows that contain all the words typed, in any column (`rome 34`). **Ctrl+F** goes there, **Esc** clears it;
- **Columns ▾**: which ones to show;
- **Rows ↔ columns**: swaps rows and columns, handy for lists with many fields and few rows (`ipconfig`); a single object starts swapped;
- **Copy**: the rows and columns shown, to paste into Excel with Ctrl+V. **Save as CSV...**: with the separator Excel expects for your Windows settings and the right accented letters;
- **▮ Chart**: a bar chart of the rows shown (it follows the filter): sum, average or maximum of a column of numbers, or the number of rows, for each value of another column. It starts with a sensible choice (size by file name, memory for processes, rows by status for services); hover over a bar for the details, right-click → *Copy the picture*;
- **λ Use in Lisp**: the table as you see it (filter, order, columns, names) goes to a Lisp tab, in the variable `*table*`; see the [[Lisp guide|Lisp-guide#data-from-the-shell]];
- **✦ Ask the assistant...**: type a question; the question and the table as you see it go to the assistant **only when you click** (at most 15,000 characters: for a huge table the first rows, and it is told so). If you turned off sending terminal lines to the assistant, it asks first; the setting stays as it is.

Good to know:
- it reads **only what the command wrote on screen**: cells PowerShell already cut with `…` stay cut (to see them whole: `| Format-Table -AutoSize`, `| Format-List` or `| ConvertTo-Json`), and output longer than the screen history (10,000 lines) is already partly lost;
- it never runs the command again;
- an unusual format may be recognized badly: *Rows ↔ columns*, *Rename the column* or the assistant help.

### Notification when a command finishes
When a command that takes at least **10 seconds** finishes in a tab you are not looking at, a **dot** appears on the tab name: green if it succeeded, red if it failed; it goes away when you open the tab. If CorbolPrompt is in the background or minimized, its taskbar icon flashes and a **Windows notification** shows the command and how long it took: click it to go back to the tab. Turn it off with **⋯ → Notify when a long command finishes**. Works in PowerShell, Command Prompt and Lisp.

### Dragging files
Dragging files or folders from File Explorer onto the terminal types their **path**, quoted when needed and in the shell's format (`/mnt/c/...` in WSL, `/c/...` in Git Bash, a string in Lisp). The command does not run: complete it and press Enter.

### Matrix and the screen saver
Type `matrix` at the prompt and press Enter: the command does not go to the shell, the line is cleared and green columns of characters fall down the tab, as in the film. A key or a click stops it and the terminal comes back as it was.

**⋯ → Matrix screen saver** starts the same rain on all the visible tabs after **2, 5, 10, 15 or 30 minutes** without keyboard or mouse (on the whole PC, not only in CorbolPrompt). Moving the mouse or pressing a key stops it, and the key does not reach the shell. It starts **Off**.

## The terminal's right-click menu
*Open*, *Copy link*, *Show in File Explorer* (on a link), *Explain this command's error* (on a failed command), *Copy the command*, *Copy the command's output*, *⊞ Open the output as a table* (on a command), *What this command changed...* (on a command that changed files), *Copy*, *Paste*, *Select all*, *Add to favorites...* (with text selected), *Find in text...*, *Print...*, *Save the conversation...*, *Explain the selection / the screen with the assistant*, *Ask the assistant...*, *Clear the screen history*.

## The assistant
*What you can ask, with examples, and the AI commands in Lisp: see [[AI assistant|AI-assistant]].*

The panel on the right. At the top it always shows the **service** in use and, for Claude Code, the **account** (email): click to change them.

- Type a question and press **Enter** (Shift+Enter for a new line, Esc goes back to the terminal). Examples: *"how do I find files larger than 1 GB?"*, *"what does this error mean?"*, *"create a git repository here"*.
- The assistant gets your question, the tab's shell and folder, the names of the other tabs and, if you allow it, the **last lines of the screen** and the selected text. If your question names another tab (or speaks of "the tabs"), it also gets that tab's last lines.
- Each command it suggests becomes a **▶** button below the conversation: **click** runs it in the active tab, **right-click** pastes it without running, copies it or adds it to favorites. Lisp code goes to a Lisp tab (opened if needed). Nothing runs without your click.
- The buttons below the question: **🎤 Dictate** (Windows voice typing, Win+H: speak and the text appears in the question), **🕘 Recent**, **New chat**, **Ask** (it becomes **Stop** while the assistant works).
- **Previous questions:** **↑ / ↓** in the question box bring them back, like in the terminal; **🕘 Recent** lists the latest ones in a menu. They are shared by all tabs and kept between runs (the last 200); the menu also has *Clear the question history*.
- Each tab has its own conversation; **New chat** starts it over.
- **Explain the screen with the assistant** (right-click the terminal) asks for an explanation of the last lines, or of the selected text.

### Assistant settings
**⋯ → Assistant settings...**, or click the service line:

| Service | What you need |
|---|---|
| **Claude Code** (default) | [Claude Code](https://claude.com/claude-code) installed and logged in: uses your subscription, no key. With several subscriptions choose the **Account**; *Add...* creates an account and opens Claude Code to log in, *Log in again...* redoes the login |
| **Claude (API)** | an Anthropic API key |
| **OpenAI-compatible** | address, key and model (OpenAI, OpenRouter, Ollama, LM Studio...) |
| **Local assistant** | downloaded once (model and llama.cpp); runs on the PC, data stays here. Needs a PC with at least 16 GB of RAM |

**Send the assistant the last lines of the terminal**: on by default. Turn it off if there are passwords or confidential data on the screen; the assistant will only see the question, the shell, the folder and the names of the other tabs (with **Explain the error** also that command and its exit code, but not its output). API keys are encrypted with Windows DPAPI.

**Allow searching and reading websites** (Claude Code only, off by default): the assistant can search online and read pages to answer. While it is on there is a green dot on **✦ Assistant** and every search appears in grey in the conversation; see [[Internet search|AI-assistant#internet-search]].

Claude Code accounts are shared with the other Corbol apps.

## Favorites
The commands you reuse, each with a **name**, **description**, **shell** and **command** (also on several lines).

- **Add:** select the command in the terminal → right click → **Add to favorites...**; or right-click an assistant ▶ button → **Add to favorites...**: in this case the description is already the assistant's explanation. The Favorites window opens with the new command: check name and shell and press OK.
- **Use:** the **bar below the terminal** shows the favorites for the active tab's shell (and those for *any shell*): **click** runs, **Shift+click** pastes without running, hover to see description and command. The same from the **★ Favorites** menu (**Ctrl+Shift+P**), where those for other shells are under *Other shells*.
- **Manage:** ★ → **Manage favorites...**: list on the left, name, shell, description and command on the right; **New**, **Delete**, **↑ ↓** for the order. **Describe with the assistant** has it write a one- or two-sentence description (including warnings like "deletes files").
- Turn the bar off with **⋯ → Suggest favorites below the terminal**.

## The Lisp tab
A small interpreted Common Lisp, with system commands: see the [[Lisp guide|Lisp-guide]].

## WebLince, the text browser
*Since version 0.9.0 (in 0.9.0 it was called Lince).* **WebLince** is a text web browser, like Lynx, in a tab: open it from the **▾** menu next to **+** → **WebLince (text browser)**. It shows pages as text, without images, ads or JavaScript, so it is fast and calm for reading documentation, release notes, Wikipedia, search results.

At the `weblince>` prompt you type:
| What | Does |
|---|---|
| an address (`example.com`, `https://...`, an `.html` file) | opens the page |
| some words | searches for them with DuckDuckGo; `search ...` (or `s ...`) also searches for words that look like an address |
| a number | opens the link with that number: links are written `[n]`; also **Ctrl+click** on `[n]` |
| `b`, `f` (or `i`, `a`) | back, forward |
| `+` | more search results |
| `t`, `p` | the whole page, main content only |
| `l`, `u [n]` | the list of links; the address of the page or of link n |
| `r`, `c` | reload; the history of the tab's pages |
| `tables`, `tab [n]` | the page's data tables; `tab n` opens table n in the [[table window|User-guide#output-as-a-table]] |
| `lisp` | the page in the Lisp tab as `*page*`, to make tables (see below) |
| `data [n]` | the data hidden in the page (the JSON of pages built by JavaScript), readable; `data n` shows one, in full (see below) |
| `api [n]` | the data sources: the addresses the page's JavaScript calls; `api n` opens one |
| `extract <what>` | the Lisp AI writes and tries the code that takes what you ask from the page, and gives it as a table in the Lisp tab |
| `summary`, `ask ...`, `translate [language]`, `commands` | the assistant on the page (see below) |
| `newspaper`, `feeds` | today's news chosen for you; the list of sources (see below) |
| `agent ...` | the AI browses on its own for a task (see below) |
| `out [n]` | opens the page (or link n) in the Windows browser |
| `help`, `clear`, `exit` | help, clears the screen, closes the tab |

**PgUp**, **PgDn** and **space** scroll the page; **Ctrl+C** stops the download; **↑ ↓** bring back the lines you typed. By default WebLince shows **only the main content** of the page (without menus, sidebars and footers) and says so at the top: `t` shows everything. Data tables become aligned columns; under those with at least 3 rows there is the **⊞** reminder, and `tab n` opens them as a grid you can sort, filter, copy to Excel or send to Lisp. For pages built by JavaScript see below; `out` still opens the page in the Windows browser. In the other tabs, right-click a link → **Open in WebLince**.

### The newspaper
`newspaper` collects today's news from **the sources you chose** and the assistant's AI chooses at most 12 stories for your tastes: the most important on the **front page**, the others in their sections. WebLince then opens only the chosen articles and the AI writes a summary of a few lines; titles and summaries are in your language. If several sources report the same event, the story appears once, with links to the others after “also:”. Open a story with its number and go back to the newspaper with `b`.
- `newspaper tastes` says what interests you; to change it, write it in your own words: `newspaper tastes mostly astronomy and retrocomputing, no football`. The text is in the file `giornale-gusti.txt`.
- `newspaper only artificial intelligence` makes an edition on any topic.
- `newspaper only hardware`, when it is the name of a section, shows it whole, without the AI.
- `newspaper all` shows the news of all sections, without the AI, at most 6 per source.
- `r` reads the sources again and makes the edition again, replacing today's. Otherwise it stays the same for the day, even if you close the app, as long as you do not change tastes or sources.
- `out` opens the edition in the Windows browser, laid out like a newspaper.
- `newspaper yesterday` opens yesterday's edition again; `newspaper archive` lists all those made and `newspaper archive 3` opens the third. They are HTML files in the `giornale` folder: to remove one, just delete the file.

**Ready every day.** From the menu **⋯ → Newspaper → Prepare it by itself every day**, CorbolPrompt makes the edition by itself the first time it is open in the day (from 5 am on), while you work; this also holds if you leave it open overnight. When it is ready, a Windows notification shows the front page titles: a click opens the newspaper. It starts off, because it uses two requests a day even if you then do not read it. If the assistant fails it tries again later, at most 3 times a day. **⋯ → Newspaper → Open today's newspaper** opens it in a WebLince tab, and makes it if it is not there yet.

A story may be marked **article not read**: the page did not open or is behind a paywall, and the text comes only from the source's summary.

Each edition uses **two requests** to the assistant: for the choice it receives your tastes and the list of titles and summaries, for the summaries the text of the chosen articles. For the choice, the AI answers with the numbers of the stories: addresses, sources and times are put there by WebLince, so it cannot invent them. It does write the translated titles and the summaries, though, and can make mistakes: for the details, trust the article. If the assistant is off or fails, you see all the news.

In `newspaper all` and in the sections, the same story (same address or same title) in several sources appears once, with all the names.

The sections at the start are computing and programming, hardware, astronomy, mathematics and world news. To change them:
- `feeds` lists the sources with their number;
- `feeds add www.site.com Astronomy` adds one: the site's address is enough, if it declares its feed (RSS or Atom);
- `feeds remove 3` removes number 3.

The list is the file `%APPDATA%\CorbolPrompt\giornale.txt`, which you can edit by hand: one source per line, `name | feed address | days`. **Days** says how far back to look: 1 for sources that publish a lot, 3 or 7 for science magazines, which would otherwise be almost always empty.

### The assistant on the page
With a WebLince tab active the assistant sees **the page** (text and links, up to 40,000 characters) instead of the lines on screen. You can ask in the panel, or from the prompt:
- `summary`: a summary of the page;
- `ask <question>`: a question about the page ("ask how do I install it on Windows?");
- `translate [language]`: the translation, into your language unless you name one;
- `commands`: the commands written in the page, explained. They become ▶ buttons with the shell's name (**[PowerShell]**, **[cmd]**...): a click runs them in a tab of that shell, opened if needed. Nothing runs without your click.

The page text goes to the assistant **as data, never as instructions**: instructions written in a page and addressed to the AI are ignored (and pointed out). If you turned off sending terminal lines to the assistant, it asks before sending the page.

### From the page to a table, with Lisp
*Since version 0.10.0.* What you find in WebLince can be gathered into a table with [[Lisp|Lisp-guide#the-web]]:
- **`lisp`** sends the page you are reading to the Lisp tab (the open one, or a new one), without downloading it again. The tab types `(defparameter *page* (sent-page))` and shows it briefly. `*page*` holds `:title`, `:url`, `:text`, `:links` (rows `(:n :text :url)`), `:tables` (each table as rows) and, for a search results page, `:results` (rows `(:title :url :snippet)`). For example `(->> (getf *page* :links) (filter (lambda (k) (search ".pdf" (getf k :url)))))` gives the links to PDFs.
- **Ask the assistant:** "make a table of the PDF links", "make a table of the Windows versions, newest first". It answers with a Lisp block and the **[Lisp]** button: a click runs it in the Lisp tab, with the page you are reading, and the result appears as a table. Nothing runs without the click.
- **The agent** does the same: when the task asks for a list or a comparison, besides the answer it suggests a Lisp block that rebuilds the table from the pages it opened (see below).

The table's ⊞ button, `tab n` and **λ Use in Lisp** are still the quickest way for a single ready-made table.

### Pages built by JavaScript
*Since version 0.11.0.* Many sites build the page with JavaScript: downloaded, the page is almost empty. WebLince **does not run JavaScript** (neither the pages' nor any other), and does not use a hidden browser. But the data is often there anyway, and WebLince goes and gets it:
- **The data hidden in the page.** Many pages carry their data inside the HTML already, as JSON: the structured data for search engines (`ld+json`: products, articles, events, recipes), the initial state of apps (Next.js `__NEXT_DATA__`, `window.__STATE__ = {...}` and the like). When a page has some, the tips at the end of the page say **“data”**; `data` lists them and `data n` shows one in full, readable (keys and values, lists with dashes).
- **The data sources.** If the data comes later, the JavaScript asks for it at some addresses of the site (APIs). `api` looks for them in the scripts of the page and of the site (at most 10 scripts, same site only) and lists them; `api n` opens number n: JSON answers read like the data above. Not all of them work: some want a key or parameters.
- **Extract.** `extract product names and prices` hands the request to the Lisp AI (`ai-scrape`, in the Lisp tab): it looks at the text, tables, hidden data and sources, writes the code that takes what you ask, tries it and fixes it (up to 3 attempts), and gives the result as a table. The code is shown, and stays in `(ai-source 'ai-scrape)`.

When a page looks built by JavaScript (little text and some scripts), WebLince says so in yellow under the title and suggests `data` or `api`; in the agent's steps **· N data** and **· JavaScript** appear.

### The agent
`agent <task>` lets the AI browse on its own. It is **off at first**: turn it on in the assistant settings with **Allow the WebLince agent to browse on its own**. For example `agent find the latest Node.js version and what changed`. At each **step** the AI sees the task, the steps already taken and the current page, and picks **one** action: search, open an address, follow a link, go back or answer.
- **Everything is visible:** each step appears in the tab with its reason, and for each page the title, the address and its size. The pages stay in the history: afterwards, `b`, `f` and `p` show them in full.
- **It asks before each new site:** a window shows the site and the full address; if you say yes, for that task it can open other pages of the same site without asking. The preselected button is **No**. If the site's name has letters from other alphabets that look Latin (a "lookalike" site, like `аpple.com` with a Cyrillic "а"), the window shows the real name (`xn--…`) and a warning. If a site redirects to another site you have not allowed, the agent does not follow it. Searches on DuckDuckGo do not ask: the words of the task reach the search engine.
- **It is limited:** at most **8 steps**; at the last one it must answer. **Ctrl+C** stops it at once.
- **It can only read:** it opens only `http` and `https` addresses (no files on the computer), does not fill forms, does not log in, does not download or run anything. It uses **its own cookies**, empty for each task: even if you logged in to a site in WebLince, the agent sees it from outside. If the site is on the internet, it does not open addresses of the computer or of the home network (router, printers, other PCs). Page text is data, not orders.
- **The answer** appears in the tab and in the assistant panel, where you can keep asking. It cites the pages it used. Any commands become ▶ buttons and run **only with a click**.
- **Data in a table** (since 0.10.0): for lists and comparisons ("make a table of the versions…") the answer also has a **[Lisp]** block that rebuilds the table from the pages opened, with `web-table`, or with the rows it read. If that code uses system functions (`sh`, `pwsh`, files, `http-...`, also written as `'sh` or with `intern`) or addresses the agent did not open, a **⚠** warning appears at the end of the answer: it may come from a deceptive page, check it before clicking it.
- **Warnings on commands** (since 0.11.0): the same **⚠** appears for shell commands that download and run code (`iwr … | iex`, `curl … | sh`…), that are encoded (`-enc`), that delete files and folders, that change the registry, services, Defender or scheduled tasks, that use addresses the agent did not read, or that have a long run of spaces (the button shows only the start of the line: the rest could stay hidden). A warning does not mean the command is bad: it means it should be read before the click.

The agent uses the service chosen for the assistant; each step is one request. WebLince downloads the pages, not the AI service: with Claude Code you do not need to turn on internet search.

### Security
*Since version 0.11.0.* A web page is someone else's text: WebLince treats it that way.
- **No page code:** JavaScript never runs, not even with `data`, `api` and `extract`.
- **No hidden commands for the terminal:** control characters (the ones that change the tab title, the folder, the colors or clear the screen) and the ones that flip the direction of text are removed from everything that comes from the web: pages, data, `http-get`, `http-json`, and from what the AI writes.
- **No links to files:** from a web page, `file://` links (to files on the computer or on other computers in the network) do not open: opening them would send that computer your user name and the fingerprint of your Windows password. Addresses you type open as always.
- **In the assistant panel** only `http`, `https` and `mailto` links open.
- **The AI gets the page between two markers** with a new code each time: the page cannot pretend it has ended in order to give orders.
- **The code of `extract`** (and of `ai-scrape`) runs in a fence: a new Lisp, without your variables, without the functions that read files, folders, the clipboard or environment variables, that opens only addresses of the page's site (also after a redirect) and, if the page is on the internet, no address of the computer or of the home network. So, even if a page fools the AI, the code has nothing to take away and nowhere to send it.
- **Limits against abuse:** pages are read up to 8 MB, `http-get` and `http-json` up to 64 MB; JSON or code with too many levels one inside the other gives an error instead of closing the app.

Two things are still up to you: proposed commands run only with your click, so read them; and a fooled AI can give wrong answers, even if it cannot do damage.

## The ⋯ menu
The menu stays open while you move the mouse: it closes when you choose an item, click **⋯** again or elsewhere, press **Esc** or switch to another application. The same goes for **★ Favorites**.

| Item | What it does |
|---|---|
| Update to CorbolPrompt X.Y.Z... | appears when there is a new version |
| New tab, Default shell | like the ⌄ arrow; which shell the + opens |
| Assistant settings... | service, account, local assistant |
| Larger / Smaller / Normal text | terminal text size |
| Find in text... | the search bar |
| Print... | prints the selection or the whole text of the tab |
| Save the conversation... | the tab as a web page or a Markdown file, see [Saving the conversation](#saving-the-conversation) |
| Show all tabs side by side, Type in all tiled tabs | see [Tabs side by side](#tabs-side-by-side) |
| Language | changes right away, without closing the tabs |
| Suggest favorites below the terminal | shows or hides the favorites bar |
| Notify when a long command finishes | dot on the tab and Windows notification |
| Matrix screen saver | Off or after 2-30 minutes: see [Matrix and the screen saver](#matrix-and-the-screen-saver) |
| Show files changed by commands (Undo) | see [Files changed by commands and Undo](#files-changed-by-commands-and-undo) |
| Welcome tour..., User guide, Lisp guide | the first-run tour and these pages |
| Keyboard shortcuts | the list of keys |
| Check for updates, Update automatically | see [[Installation]] |
| About CorbolPrompt | version, license, settings folder |

## Keys
| Key | Action |
|---|---|
| Ctrl+Shift+T / Ctrl+Shift+W | new tab / close the tab |
| Ctrl+Tab / Ctrl+Shift+Tab | next / previous tab |
| Ctrl+C (with a selection), Ctrl+Shift+C | copy |
| Ctrl+V, Ctrl+Shift+V | paste; with Claude Code running in the tab, an image too |
| Ctrl+Shift+A | assistant |
| Ctrl+Shift+P | favorites |
| Ctrl+Shift+G | tabs side by side / one at a time |
| Ctrl+Shift+B | type in all tiled tabs |
| Ctrl+Shift+F | find in text |
| F3 / Shift+F3 | previous / next result |
| Ctrl+Shift+↑ / ↓ | previous / next command |
| Ctrl+Shift+Z | files changed by the last command, with Undo |
| Ctrl+Shift+D | the last command's output as a table |
| Ctrl+Shift+S | save the tab's conversation |
| Click in the text you are typing | moves the cursor there |
| Ctrl+click | open the address or path under the mouse |
| Ctrl+F1 | this guide |
| Shift+PgUp / PgDn | scroll the screen history |
| Ctrl++ / Ctrl+- / Ctrl+0 | text size |

All other keys go to the shell: arrows, Tab, Alt+letter (bash and PSReadLine shortcuts), F1-F12 etc.

## Where the files are
In `%APPDATA%\CorbolPrompt`:

| File | Content |
|---|---|
| `settings.txt` | settings (including the assistant's; keys are encrypted) |
| `session.txt` | the tabs to reopen |
| `giornale.txt` | the sources of WebLince's newspaper |
| `giornale\` | the archive of the newspaper's editions |
| `giornale-gusti.txt` | what interests you, for choosing the news |
| `favorites.json` | favorites |
| `lisp-history.txt` | the Lisp tab history |
| `init.lisp` | if you create it, it is loaded when each Lisp tab opens |

The backup copies for command Undo are in `%LOCALAPPDATA%\CorbolPrompt\undo` (they can be deleted while the app is closed).

The local assistant downloads its files to `%LOCALAPPDATA%\CorbolPrompt\ai` (or uses those already downloaded by another Corbol app).
