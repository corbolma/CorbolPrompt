# AI assistant

There are three ways to use AI in CorbolPrompt:

| Where | How | What for |
|---|---|---|
| [The panel](#the-panel) | **Ctrl+Shift+A**, then write in plain English | asking for commands, explanations, scripts |
| [Clicks in the terminal](#clicks-in-the-terminal) | **✦ Explain the error**, right click | having what you see explained, without typing |
| [The Lisp tab](#ai-commands-in-lisp) | `(ask ...)`, `(ask-data ...)`, `(ai-defun ...)`, `(ai-scrape ...)`, `(why)` | using AI inside a program, on real data |

**There are no special commands to learn** for the panel: just write a sentence. The AI **never runs anything by itself** in the terminal: it suggests, you press ▶.

## Getting started
1. **⋯ → Assistant settings...** and choose the [service](#choosing-the-service). If you already use Claude Code and are logged in, there is nothing to set up.
2. Press **Ctrl+Shift+A** and type, for example, *"which files here are larger than 100 MB?"*, then **Enter**.
3. The answer appears in the panel; below it, each suggested command is a **▶** button. A click runs it in the active tab.

## The panel
### What you can ask
| You want... | Type for example |
|---|---|
| a command | *"how do I find files larger than 1 GB?"* · *"which program is using port 8080?"* |
| to understand an error | *"what does this error mean?"* · *"why doesn't it work?"* |
| to understand output | *"summarize what is on the screen"* · *"which of these services can I stop?"* |
| to understand a command | *"what does `robocopy /MIR` do? is it dangerous?"* |
| a script | *"write a script that renames all photos with their date"* |
| to use git | *"create a git repository here"* · *"undo the last commit without losing the changes"* |
| to translate between shells | *"how do I write `grep -r` in PowerShell?"* |
| to look at another tab | *"look at the server tab: did it start?"* · *"compare the two tabs"* |
| Lisp code | *"write a Lisp function that counts the words in a file"* |
| to adjust the answer | *"do it with cmd"* · *"only .pdf files"* · *"explain it more simply"* |

Follow-up questions continue the conversation: the assistant remembers the last 12 messages (6 questions and 6 answers). Each tab has its own; **New chat** starts it over.

For better answers: work in the right tab and folder (it knows them), **select in the terminal** the text you are talking about, and say what you want to achieve rather than how.

### The ▶ buttons
Below the answer there is a button for each command (8 at most). They replace those of the previous answer.

| Action | What it does |
|---|---|
| **click** | runs the command in the active tab |
| **right click → Paste without running** | types it in the terminal: you edit it and press Enter yourself |
| **right click → Copy** | copies it to the clipboard |
| **right click → Add to favorites...** | saves it, with the assistant's explanation as the description |
| **hover** | shows the whole command |

Buttons marked **[Lisp]** open a Lisp tab if there isn't one. When **Type in all tiled tabs** (⇶) is on, the command goes to all of them.

**Read the command** before pressing ▶: the assistant warns you when a command deletes, overwrites or changes settings, but it can be wrong.

### Remembering an answer
*Since 0.15.0.* **★ Remember...**, below each answer, saves it in the [[Lisp memory|Lisp-guide#the-memory]]. A window opens where you can correct the question and the answer:

- write the question so that it makes sense on its own, even in a month: *"why doesn't it work?"* alone says nothing;
- **It may change** makes the answer valid only for the days you choose;
- if the question already has an answer, the window tells you: saving replaces it.

Then you get it back in the Lisp tab with `(know "question")`, without AI. The panel itself does not search the memory: it always asks the AI. Recognized passwords and keys are not saved.

### Keys and buttons for the question
| Key or button | What it does |
|---|---|
| **Ctrl+Shift+A** | shows or hides the panel |
| **Enter** / **Ask** | sends the question |
| **Shift+Enter** | new line |
| **Stop** | stops the answer |
| **↑ / ↓**, **🕘 Recent** | previous questions (the last 200, shared by all tabs) |
| **🎤 Dictate** | Windows voice typing (Win+H) |
| **New chat** | starts the tab's conversation over |
| **Esc** | goes back to the terminal |

## Clicks in the terminal
| Action | What it asks the assistant |
|---|---|
| **✦ Explain the error** button (bottom right), or a click on the **red mark** in the margin | why that command failed, and the corrected command |
| right click → **Explain this command's error** | the same, for a command further up |
| right click → **Explain the screen with the assistant** | what happened in the last lines |
| right click with text selected → **Explain the selection with the assistant** | what that text means |
| right click → **Ask the assistant...** | opens the panel so you can type the question |
| ★ → Manage favorites → **Describe with the assistant** | writes the description of a favorite |

The red mark and **✦ Explain the error** are available in PowerShell and Lisp; in the other shells use *Explain the screen*.

## AI commands in Lisp
*Since version 0.4.0.* Type them in a **Lisp** tab (the **⌄** arrow next to the +). **Ctrl+C** stops the wait.

| Command | What it does |
|---|---|
| `(ask "question")` | answers with text |
| `(ask "question" data)` | the same, about some data: a text, a list, rows from `ps` |
| `(know "question")` | *since 0.15.0:* like `ask`, but next time the PC answers, spending no tokens: see [[The memory|Lisp-guide#the-memory]] |
| `(ask-data "request" :fields '(:a :b))` | answers with a table of **data** the program can use |
| `(ask-data "request" data :fields '(:a :b))` | builds the table from a text, a list or rows from `ps` |
| `(ai-defun name (arg) "what it does" :examples (...))` | writes a function and tries it on the examples |
| `(ai-scrape "address" "what")` | *since 0.11.0:* takes what you ask from a web page and gives it as a table (also from pages built by JavaScript); the code runs in a fence |
| `(ai-source 'name)` | the code of a function written by `ai-defun` (or of `'ai-scrape`) |
| `(why)` | explains the last error in the Lisp tab and fixes it |

### Asking a question
```lisp
(ask "What is the command that shows the IP address?")

; about a file
(ask "Summarize in three lines" (read-file "notes.txt"))

; about the output of a command
(ask "Are there any errors? Which ones?" (run "git status"))

; about real data from the system
(ask "Which of these processes looks odd?"
     (take 20 (ps "Get-Process | Select-Object Name, Id, Path")))
```

### Getting data instead of text
```lisp
; a table from nothing
(ask-data "The 3 largest cities in Italy" :fields '(:city :population))

; data taken from free text
(ask-data "Extract the expenses"
          "yesterday 12 euros for lunch, Monday 45 for gas"
          :fields '(:what :euros))

; then work on it like any other table
(sum-by :euros *1)
```
`*1` is the last result. With `:fields` the result is always a list of rows with those fields.

### Having a function written
```lisp
(ai-defun days-between (a b) "days between two \"yyyy-mm-dd\" dates (b minus a)"
  :examples ((days-between "2026-01-01" "2026-01-31") 30
             (days-between "2024-02-01" "2024-03-01") 29))

(days-between "2026-01-01" "2026-12-25")   ; → 358
```
In the examples a call alternates with the expected result. If an example does not match, the AI gets the error and tries again, up to 3 times. If the function uses system commands (`sh`, `ps`, files...) it is **not tried**, and you are told: read it before using it.

To have it every time you open a Lisp tab, save it in `init.lisp`:
```lisp
(append-file (concatenate 'string (getenv "APPDATA") "/CorbolPrompt/init.lisp")
             (ai-source 'days-between))
```

### Understanding an error
```lisp
(car 5)     ; error
(why)       ; explains the cause and shows the corrected code
```

All the details are in the [[Lisp guide|Lisp-guide#ai-in-the-language]].

## Choosing the service
**⋯ → Assistant settings...**, or click the line at the top of the panel, which always shows the service in use. It applies to both the panel and Lisp.

| Service | What you need | Models |
|---|---|---|
| **Claude Code** (default) | [Claude Code](https://claude.com/claude-code) installed and logged in; uses your subscription, no key | the account's default, or opus, sonnet, haiku |
| **Claude (API)** | an Anthropic API key (pay as you go) | chosen from the list |
| **OpenAI-compatible** | address, model and, if the service asks for it, a key: OpenAI, Mistral, OpenRouter, Groq, Ollama, LM Studio (from the **Service** list, since 0.12.0)... | the one you type |
| **Local assistant** | a PC with at least 16 GB of RAM; downloaded once (about 6 GB) | Ministral 3 8B or Qwen3.5 9B |

- **Several Claude Code accounts:** choose one under **Account**; *Add...* creates one, *Log in again...* redoes the login.
- **List**, next to the model of the OpenAI-compatible service, shows the available models; **Show** reveals the typed key.
- **Effort** (Claude with key): low is faster, high more thorough.
- **Test connection** asks the chosen service a minimal question, even before saving.
- **Use the AI assistant in CorbolPrompt**: untick it to turn the assistant off; when off, no request leaves.
- **Internet search:** Claude Code only, see [below](#internet-search).
- **Local assistant:** free, and data stays on the PC, but it is slower and less accurate: fine for simple questions. The first answer is slow because the model has to load; after 5 minutes without questions it closes and frees the memory.
- **Your own model:** at the bottom of the local models list, *Choose a .gguf file…*. With your own file CorbolPrompt uses text only.
- **Measure speed** tries the local assistant on the processor and on the graphics card, and picks the latter only if it is at least 30% faster.

## Personal data
*Since 0.12.0.* Towards online services (Claude Code, Claude API, OpenAI-compatible services) personal data leave as **placeholders** and come back real in the answer, only on your PC: PC and user name, emails, phone numbers, IBANs, cards, tax codes, VAT numbers, ID documents, number plates, addresses, public IPs, MACs, API keys and passwords (these never come back into the text).

```
you write:        why can't MARIO-PC send mail to mario.rossi@acme.it?
leaves:           why can't [PC_1] send mail to [EMAIL_1]?
comes back:       ... check the settings of MARIO-PC ...
```

In **⋯ → Assistant settings**:
- **Personal data**: *Hide them from online services* (recommended), *Hide everything* (also home IPs, file names, identifiers) or *Do not hide them*.
- **Private words**, separated by `;`: names of customers, of the company, of projects.
- **See the hidden data...** opens the table of this session's placeholders: the kind and the real value of each one (passwords and keys stay covered until you tick **Show passwords and keys**). The table is only in memory and is emptied when you close the app.
- The local assistant sees everything: data does not leave the PC.

**See what is sent...**, at the top of the assistant panel (*since 0.14.0*), shows the tab's last request as it left: the conversation, the terminal lines and the question, and in another tab the app's instructions. Placeholders are highlighted in yellow, so you see at once whether something was left in clear. The copy is only in memory and **New chat** deletes it. It covers the panel's questions, not Lisp or the WebLince agent; Claude Code may add information of its own (for example about the account), which is not shown there.

In Lisp `(ai-anon "text")` shows the text exactly as it would leave. Recognition is made of rules (with the check digits of IBANs, cards, tax codes and VAT numbers): a person's name written inside the text is not recognised unless it is among the private words.

## The same settings in all apps
The settings window is the same in all Corbol apps: only the text at the top and the app's **options** box change. *Since 0.12.0.* With **Same settings in all Corbol apps** (at the bottom of the window) service, keys, models, personal data and private words also apply to the other apps that share them (CorbolIp, CorbolSys, CorbolSup, CorbolPad, CorbolCalc, CorbolImg, CorbolMusic, CorbolFile, Corbol3D, CorbolZ). They are in `%APPDATA%\Corbol\ai.txt`, with the keys encrypted. If you untick it, the app goes back to its own settings. In **CorbolSuite**, **AI assistant** button, the same settings are chosen in one place, with the list of installed apps and a box for each (changed while the app is closed).

## Internet search
*Since version 0.6.0, Claude Code only.* If you allow it, the assistant can **search the internet and read web pages** to answer: useful for documentation, recent versions, little-known error messages.

- Turn it on in **⋯ → Assistant settings... → Allow searching and reading websites**, under Claude Code. It starts **off**.
- While it is on there is a **green dot** on the **✦ Assistant** button (its tooltip explains it) and a note at the start of every new chat.
- Every search or page opened appears in the conversation as a **grey line**, for example *(searches the internet: “...”)* or *(opens https://...)*. When it uses information found online, the assistant ends the answer with the addresses of the main sources.
- It can only search and read: it doesn't read files or run commands. Web pages are treated as data, not instructions: it doesn't suggest a command just because a page says so.
- Words from your request may reach the search engine and the sites opened. **Check commands found online** before running them.

## In WebLince
In the [[WebLince|User-guide#weblince-the-text-browser]] tab, the text browser, the assistant sees the page instead of the screen: `summary`, `ask ...`, `translate` and `commands` (the page's commands as ▶ buttons for the shell tabs). Since 0.10.0, to put data from the page in a table ("make a table of the PDF links") it suggests a **[Lisp]** block that runs with a click in the Lisp tab, with the page you are reading. With `agent <task>` the AI browses on its own (if you allow it in the settings, and it asks before each new site), at most 8 steps, in plain sight; the answer arrives in this panel. In both cases page text is data, never instructions: since 0.11.0 it reaches the AI between two markers with a new code each time, which the page cannot imitate. In the panel only `http`, `https` and `mailto` links open. For pages built by JavaScript, `extract <what>` has the Lisp AI write the code that takes the data (see [[Pages built by JavaScript|User-guide#pages-built-by-javascript]]).

## What is sent
| | When |
|---|---|
| the question, the tab's shell and folder, the names (with shell and folder) of the other tabs, the tab's conversation | always, with a question in the panel |
| the last 80 lines of the screen and the selected text | if **Send the assistant the last lines of the terminal** is on (it is by default) |
| the last 40 lines of another tab | as above, and only if you name it in the question or speak of "tabs" |
| the command and its exit code | with **Explain the error** |
| that command's output | with **Explain the error**, if the option is on (up to 0.4.0, even when off) |
| the question, the command and the table as you see it (rows and columns shown, at most 15,000 characters) | with **✦ Ask the assistant...** in the [[table window|User-guide#output-as-a-table]]; if the option above is off, it asks first |
| only the question and the data you pass | with `ask` and `ask-data` |
| the question and, if there are similar ones, up to 3 questions already asked (never those taught with `learn` or asked to the local model); to learn a calculation also the answer and, if an attempt fails, the error | with `know`, when the memory is not enough |
| the name, arguments, description and examples; if an attempt fails, the error | with `ai-defun` |
| the request, the address, title, start of the text (4,000 characters), tables, hidden data and data sources of the page; if an attempt fails, the error | with `ai-scrape`, and with `extract` in WebLince |
| the code and the error | with `(why)` |
| the goal, the tools and their results (private data only after your yes, or never with the *only to the local assistant* option) | with `(agent ...)` in Lisp |
| the question and the document passages found (up to 6) | with `(ask ... :docs ...)` in Lisp |
| the shell and the command | with **Describe with the assistant** |
| the title, address, text (up to 40,000 characters), links, list of tables (number, rows, column names) and, since 0.11.0, the hidden data and data sources of the WebLince page, instead of the screen lines | with a question from the WebLince tab, `summary`, `ask`, `translate`, `commands`; if the terminal lines option is off, it asks first |
| the task, the steps taken and the current page (up to 12,000 characters) | at each step of `agent` in WebLince |
| the searches and addresses chosen by the assistant, which may contain words from the question | to the search engine and the sites, with Claude Code and [internet search](#internet-search) on |

Data goes to the service you chose, with [personal data](#personal-data) as placeholders; with the local assistant it stays on the PC. If there are passwords or confidential data on the screen, turn the option off in the settings. API keys are encrypted with Windows DPAPI. With Claude Code the assistant runs without tools: it doesn't read files or run commands; if you allow [internet search](#internet-search), it can only search and read web pages.

## If something goes wrong
| Message or problem | What to do |
|---|---|
| *Claude Code is not installed* | install [Claude Code](https://claude.com/claude-code) or choose another service |
| *not logged in* | **Assistant settings → Log in again...** and type `/login` in the window that opens |
| *invalid or missing API key* | check the key in the settings |
| *out of credit*, *too many requests* | check your account with the service, or wait a little |
| *model or address not found* | check the model name and the address |
| it doesn't see the screen or the selected text | turn on **Send the assistant the last lines of the terminal** |
| it answers for the wrong shell | switch to the right tab, or say so: *"in cmd"*, *"in bash"* |
| *IA non configurata* (AI not configured, in Lisp) | choose the service from **⋯ → Assistant settings...** |

AI answers can be wrong even when they sound sure: check commands before running them.
