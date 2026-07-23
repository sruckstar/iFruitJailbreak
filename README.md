# iFruit Jailbreak

A C# library for GTA V (ScriptHookVDotNet) that injects **contacts, phone numbers, SMS messages and emails** directly into the player's in-game cellphone via low-level global variable memory manipulation.


<center><img width="263" height="443" alt="phone" src="https://github.com/user-attachments/assets/6c407b0c-b7cb-4ca2-9428-e7f1b64f6702" /></center>



## Overview

GTA V's cellphone controller and contacts scripts (`cellphone_controller`, `appcontacts`, `cellphone_flashhand`) keep all of their state in numbered global variable arrays: the SMS feed, the email feed, and the character sheet that backs the phonebook. **iFruit Jailbreak** writes directly to these arrays and flips the bit flags the native scripts poll each frame, so the game processes the injected data exactly as if it had produced it itself.

For messages the result is indistinguishable from something the game sent:

- Native notification styling and colors
- Proper character icon rendering
- SMS/email arrival sound
- Gamepad vibration (SMS only)
- Inbox persistence across frames

For contacts the library goes a step further: because the phonebook, the *DIALING…* screen and the call screen are all drawn by the native scripts from character-sheet fields that are resolved as GXT text labels, arbitrary custom text cannot be shown through those fields alone. iFruit Jailbreak therefore repaints the relevant Scaleform rows itself so a contact can carry a **fully custom name and icon**, and it hijacks the phone's call state machine so calling the contact behaves like a real in-game call.

## Features

**Messaging**

- Send SMS messages from any built-in GTA V character or company
- Send email notifications with header, body, and sender
- Inject emails into the per-character inbox (persistent)
- Delete injected SMS messages by slot ID
- Safe multi-frame message splitting for long texts (up to 3 × 63 UTF-8 bytes)

**Contacts** *(new)*

- Add phonebook contacts with a custom name (any length on screen) and a custom icon
- Choose an icon from ~230 built-in character textures via `appContacts.ContactIcon`
- Control alphabetical placement with a sort key
- Detect when the player calls a custom contact, keep the call "connected", and end it from script
- Remove contacts by slot ID
- Survives ScriptHookVDotNet reloads without leaving broken "ghost" contacts behind

**Phone numbers** *(new)*

- Register arbitrary phone numbers the player can dial on the keypad
- Custom name and icon on the *DIALING…* and call screens, like a contact
- Detect when the player dials a number, keep the call "connected", and end it from script
- No slot is consumed — numbers cost nothing from the contact pool

## Requirements

| Component | Version |
|---|---|
| .NET Framework | 4.8 |
| ScriptHookVDotNet | 3.x (`ScriptHookVDotNet3.dll`) |
| GTA V Legacy (`GTA5.exe`) | Online 1.50 – 1.73 |
| GTA V Enhanced (`GTA5_Enhanced.exe`) | Online 1.72 – 1.73 |

## Installation

1. Copy `iFruit Jailbreak.dll` to your GTA V `scripts/` folder
2. Add `using iFruitJailbreak;` in your script file.

## Version support (automatic)

The global-variable indices this library writes into shift between GTA V title
updates, and the two editions of the game place them at different indices even
at the same Online version. Instead of hard-coding them, the mod keeps them in
version-keyed databases hosted in this repository — one per edition:

| Edition | Database | Cache file | Versions covered |
|---|---|---|---|
| Legacy (`GTA5.exe`) | [`ifruit_globals.ini`](ifruit_globals.ini) | `scripts/ifruit_globals` | 1.50 – 1.73 |
| Enhanced (`GTA5_Enhanced.exe`) | [`ifruit_globals_enhanced.ini`](ifruit_globals_enhanced.ini) | `scripts/ifruit_globals_enhanced` | 1.72 – 1.73 |

The edition is detected from the game executable name, so nothing needs to be
configured. On first use the mod reads the running GTA Online version
(`GET_ONLINE_VERSION`), downloads the matching database, picks the matching
section and caches it. That cache is reused on every later launch and is only
refetched when the game version changes or the cache file is deleted, so there
is no per-launch download. If the running version has no section in the
database, the mod raises an exception and the script stops.

**Adding a new version:** copy an existing `[x.xx]` block in the database for
your edition, change the header to the new version and fill in its indices.
Every key in a block must be present in every section — see the comments at the
top of each `.ini` for where each number comes from. No code change or rebuild
is required; clients pick it up on their next version change.

The indices are extracted from the decompiled game scripts published at
[calamity-inc/GTA-V-Decompiled-Scripts](https://github.com/calamity-inc/GTA-V-Decompiled-Scripts)
(Legacy) and
[acidlabsdev/gtav-enhanced-scripts](https://github.com/acidlabsdev/gtav-enhanced-scripts)
(Enhanced).

## Quick Start

```csharp
using iFruitJailbreak;

// SMS: messageText, senderID
appTextMessage.Send("Hey, what's up?", MessageSender.FranklinSp); 

// Email: GXT key ID of the preview text, GXT key ID of the body, sender ID
appMail.SendStrID(33, 33, MailSender.EpsilonStore);

// Contact: display name + icon. Returns the slot ID (or throws if the pool is full).
int slot = appContacts.AddContact("Custom Contact", ContactIcon.SocialClub);

// Phone number: digits the player can dial on the keypad + display name + icon.
// Returns an id used to query the call state.
int numberId = appDialer.RegisterNumber("310-2244", "Custom Contact", ContactIcon.SocialClub);
```

Contacts and phone numbers require a per-frame `Update()` call — see the sections below.

See [WIKI](https://github.com/sruckstar/iFruitJailbreak/wiki) for the full API reference.

## Project Structure

```
iFruit Jailbreak/
├── appContacts.cs          Contact injection, call hijack and Scaleform repaint
├── appDialer.cs            Keypad-dialed phone numbers and their call hijack
├── appMail.cs              Email injection API and feed rendering
├── appTextMessage.cs       Core SMS injection engine
├── Collections.cs          ContactIcon / MessageSender / MailSender constants
├── GlobalsDatabase.cs      Edition + version detection, ifruit_globals download and cache
├── GtaMemory.cs            All global variable indices, resolved from the database
└── GxtInject.cs            GXT label rewriting (long-message path)

ifruit_globals.ini          Global index database - GTA V Legacy
ifruit_globals_enhanced.ini Global index database - GTA V Enhanced
Example.cs                  Usage examples
DialerProbe.cs              Standalone read-only diagnostic for the dialed-number
                            globals (Legacy 1.73 / b3889 indices, hard-coded)
```

---

## Contacts

### Usage

A contact is created once and then serviced every frame. `Update()` drives the call state machine and repaints the phonebook, so it must run on `Tick`.

```csharp
using GTA;
using iFruitJailbreak;

public class Example : Script
{
    private bool _added = false;
    private int _slot = -1;
    private int _callEndTime = 0;

    public Example()
    {
        Tick += OnTick;
    }

    private void OnTick(object sender, System.EventArgs e)
    {
        if (!_added)
        {
            // Clear any debris left in the pool by a previous session.
            // Game and other custom contacts are left untouched.
            appContacts.SweepStalePoolSlots();

            _slot = appContacts.AddContact("Custom Contact", ContactIcon.SocialClub);
            _added = true;
        }

        // Required every frame: services calls and repaints the phonebook.
        appContacts.Update();

        // Player just called the contact.
        if (_slot != -1 && appContacts.JustConnected(_slot))
        {
            _callEndTime = Game.GameTime + 5000; // hang up after 5s
            GTA.UI.Screen.ShowSubtitle("Connection established!");
        }

        // Still on the call — end it on our schedule.
        if (_slot != -1 && appContacts.IsInCall(_slot))
        {
            if (Game.GameTime > _callEndTime)
            {
                appContacts.EndCall();
                GTA.UI.Screen.ShowSubtitle("The call has ended.");
            }
        }
    }
}
```

> Add contacts while the phone is closed (as above). The native list only learns about a slot when it (re)builds the phonebook, so a contact added while the list is open appears after the next rebuild.

### API

| Member | Description |
|---|---|
| `int AddContact(string name, string icon = ContactIcon.Default, bool allOwners = true, int sortKey = -1)` | Adds a contact and returns its slot ID. `name` is shown in full on screen. `icon` is a character texture name — use `ContactIcon.*`. `allOwners` makes the contact visible for all three protagonists; `false` adds it only for the current one. `sortKey` controls alphabetical position (`-1` uses `DefaultSortKey`). Throws if the pool is full or the icon name is too long. |
| `void RemoveContact(int slot)` | Removes a contact previously added by this session and frees its slot. |
| `void Update()` | **Call every frame.** Runs the call state machine and repaints the phonebook/DIALING/call screens. |
| `bool JustConnected(int slot)` | `true` for one frame, when a call to `slot` transitions to connected. |
| `bool IsInCall(int slot)` | `true` while the call to `slot` is connected. |
| `bool IsDialing(int slot)` | `true` while the call to `slot` is still ringing. |
| `void EndCall()` | Ends the active hijacked call and returns the phone to the home screen. |
| `void SweepStalePoolSlots()` | Clears leftover data and orphaned iFruit slots from the pool. Never touches game or live custom contacts. Safe to call before adding contacts. |
| `void RepaintContactList()` | Forces an immediate phonebook repaint. Rarely needed — `Update()` does this automatically. |
| `ContactIcon.*` | ~230 built-in character texture constants (e.g. `Michael`, `Lester`, `SocialClub`, `Default`). |
| `int DialingTimeMs` | How long the *DIALING…* screen rings before connecting (default `4000`). |
| `int DefaultSortKey` | Sort key used when `AddContact` is called with `sortKey = -1` (default `4900`). |

---

## Phone numbers

A registered number is a number the player can **type on the phone keypad and
call**, without it appearing in the phonebook. It costs no contact slot, so it
is the cheap way to add a hotline, a mission dispatcher or a hidden easter-egg
number.

Unlike a contact, a number is not a table entry the mod can write: the game
resolves typed digits against hard-coded logic in `appcontacts`. `appDialer`
therefore registers nothing with the game and instead reacts to what the game
leaves behind when *Call* is pressed — see [How it works](#phone-numbers-1).

### Usage

```csharp
using GTA;
using iFruitJailbreak;

public class DialerExample : Script
{
    private int _numberId = -1;
    private int _callEndTime = 0;

    public DialerExample()
    {
        // Separators are ignored - only the digits are matched, so this
        // matches whatever the player types on the keypad.
        _numberId = appDialer.RegisterNumber("310-2244", "Hotline", ContactIcon.SocialClub);

        Tick += OnTick;
    }

    private void OnTick(object sender, System.EventArgs e)
    {
        // Required every frame: detects dialed numbers and services the call.
        appDialer.Update();

        // Player just pressed Call on our number.
        if (appDialer.JustDialed(_numberId))
            GTA.UI.Screen.ShowSubtitle("Dialing the hotline...");

        // The call went through.
        if (appDialer.JustConnected(_numberId))
        {
            _callEndTime = Game.GameTime + 5000; // hang up after 5s
            GTA.UI.Screen.ShowSubtitle("Hotline: we hear you.");
        }

        // Still on the call - end it on our schedule.
        if (appDialer.IsInCall(_numberId) && Game.GameTime > _callEndTime)
        {
            appDialer.EndCall();
            GTA.UI.Screen.ShowSubtitle("The call has ended.");
        }
    }
}
```

> Register numbers the game does not already know. Before the phone starts
> ringing, `appcontacts` matches the typed digits against the numbers it owns —
> every contact's own number, its dialable-number table, and the cheat codes —
> and routes the call itself if one hits. `appDialer` only sees digits that
> resolve to nothing, which is exactly what an invented number does.

`appDialer` and `appContacts` are independent — each keeps its own state and
each needs its own `Update()` call if you use both.

### API

| Member | Description |
|---|---|
| `int RegisterNumber(string digits, string displayName, string icon = ContactIcon.Default)` | Registers a keypad number and returns an id used with the query methods below. `digits` may contain any separators (`"1-310-22-44"`) — only the digits are matched. `displayName` is shown in full on the call screen. `icon` is a character texture name — use `ContactIcon.*`. Throws `ArgumentException` if `digits` has no digits, `displayName` is empty or `icon` is too long; throws `InvalidOperationException` if the running version has no `DialedNumberArray` index. |
| `void UnregisterNumber(int id)` | Removes a number previously registered. If a call to it is in progress the hijack is dropped — the ring stops and the mod stops tracking the call. Use `EndCall()` first if you want the phone returned to the home screen. |
| `void Update()` | **Call every frame.** Detects dialed numbers and runs the call state machine. |
| `bool JustDialed(int id)` | `true` for one frame, when the player dials `id`. |
| `bool JustConnected(int id)` | `true` for one frame, when the call to `id` connects. |
| `bool IsInCall(int id)` | `true` while the call to `id` is connected. |
| `bool IsDialing(int id)` | `true` while the call to `id` is still ringing. |
| `void EndCall()` | Ends the active hijacked call and returns the phone to the home screen. |
| `int DialingTimeMs` | How long the *DIALING…* screen rings before connecting (default `4000`). Separate from `appContacts.DialingTimeMs`. |

> `RegisterNumber` is the only member that can throw for an unsupported game
> version. Every section in both databases currently carries `DialedNumberArray`,
> so this only happens on a version added later whose section omits the key —
> wrap the call in a `try`/`catch` if your script must keep working there.

---

## How It Works

### Messaging

GTA V's `cellphone_controller` keeps its state in numbered global variables. To inject a message iFruit Jailbreak:

1. Locates a free slot in the SMS or email feed array.
2. Writes the message data (text chunks, sender ID, timestamp, lock flag).
3. Updates a small set of single-integer globals (current slot index, sender ID, headshot ID).
4. Flips the bit flags the native controller checks each frame (`Global_9463` for SMS, `Global_4524844` for email).
5. Plays the arrival tone via `PLAY_SOUND_FRONTEND`.

The engine then calls its own rendering functions (`func_65` for the SMS feed, `func_60` for the email feed) on the data already in memory, so the mod writes no UI code.

### Contacts

The phonebook is backed by the character sheet array `Global_2339` (222 slots, stride 29). Each slot is a struct whose relevant fields are:

| Field | Meaning |
|---|---|
| `f_1` | Sort key (alphabetical weight; the native sort reads only this) |
| `f_2` | **Unused by the game** — repurposed as iFruit's ownership marker |
| `f_3` | Name label — `TEXT_LABEL_15` (15 chars + NUL) |
| `f_7` | Picture / icon texture — `TEXT_LABEL_31` (31 chars + NUL) |
| `f_12[owner]` | Phonebook "listed" flag, per protagonist |
| `f_24[owner]` | Caller-status flag, per protagonist |

The native contacts thread scans indices 0–220 only. Slots **162–220** are visible in the phonebook but are **not written to the save file**, which makes them the safe pool for injected contacts. Slots **212–214** are reserved by the game for XM25 AI contacts and are skipped, leaving a usable pool of ~56 slots.

#### 1. Writing the contact

`AddContact` finds a free pool slot and writes the sort key into `f_1`, the icon texture into `f_7`, and marks the slot as *listed* for the requested protagonists via `f_12`/`f_24`. A truncated copy of the name goes into `f_3` — it is only used internally for occupancy/sort bookkeeping, never for what you see on screen.

#### 2. Why custom names need a repaint

The native list builder (`func_319`) and the call/DIALING screens push `f_3` and `f_7` to Scaleform through `BEGIN_TEXT_COMMAND_SCALEFORM_STRING`, which **resolves its argument as a GXT text label**. Built-in contacts work because their fields hold real GXT keys; an arbitrary string like `"Custom Contact"` resolves to nothing, so the native path can never display custom text. There is no injection point in the native code to change this.

iFruit Jailbreak works around it by redrawing the affected Scaleform rows itself, pushing the text as a *literal* via the `CELL_2000` (`~a~`) placeholder plus `ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME` — the same mechanism the game uses for player-supplied strings. Because the on-screen text comes from the library's own cache and not from `f_3`, the display name is **not limited to 15 characters**.

- **Phonebook list.** When `func_319` builds the list it records a *row → slot* map in `Global_21616`. `Update()` watches for the player entering the contacts app and for that map changing, then repaints only the rows belonging to iFruit contacts using the native row format (`SET_DATA_SLOT` for view 2) and issues a single-parameter `DISPLAY_VIEW(2)` — matching the game exactly, so the cursor stays on the first contact.
- **DIALING… and call screens.** Redrawn the same way, keyed off the phone's call state, so name and icon appear while ringing and while connected.

#### 3. Hijacking the call

The phone's state lives in `Global_21610.f_1`. When the player dials an iFruit contact the library detects the *dialing* state (10), forces the phone into the connected state, plays the ring, and runs its own timer (`DialingTimeMs`) before flipping to *connected* — at which point `JustConnected` fires. `EndCall` reproduces the native hang-up sequence exactly (`RESTART_SCRIPTED_CONVERSATION`, reset the conversation timer, `STOP_SCRIPTED_CONVERSATION`, conversation-status = ended, phone → home screen).

Any exit from a hijacked call forces the phone back to the home screen. This is deliberate: the native contacts thread only terminates when the phone returns to a low state, and its dial sub-machine keeps its ringing/BUSY timers in thread-local variables. If the thread were left alive with a frozen, expired timer, a later call would instantly read as **BUSY**. Returning to the home screen lets the thread die so the next call starts fresh.

#### 4. Surviving script reloads

The character sheet lives in the game's memory and persists across a ScriptHookVDotNet reload, but the library's in-memory state does not. To avoid leaving behind an empty, permanently-BUSY "ghost" contact, `AddContact` stamps an ownership marker (`0x69467202`) into the unused `f_2` field. After a reload the fresh instance recognizes any slot carrying that marker but unknown to the current session as an **orphan** and clears it — on the first `Update()`, during `SweepStalePoolSlots()`, and when scanning for a free slot. Real game contacts never carry the marker and are always left untouched.

### Phone numbers

A keypad number cannot be injected the way a contact can: there is no writable
table behind it. When the player presses *Call*, `appcontacts` resolves the
typed digits itself — it compares them against the number of every character in
the sheet and against its own 37-entry table (`Global_8821`), both read through
`GET_FILENAME_FOR_AUDIO_CONVERSATION`, and separately against the cheat-code
table — and only then decides whom the phone is calling.

What it *does* leave behind is enough to hijack. Right before entering the
dialing state it writes the typed digits into a per-owner array and marks the
callee as the "unknown number" pseudo-slot:

```c
// appcontacts.c, Legacy b3889 (Online 1.73)
Global_10293[Global_21649 /*4*/] = { cLocal_102 };   // typed digits, TEXT_LABEL_15
Global_8817 = 144;                                   // callee = unknown number
```

On the Enhanced builds the same two lines appear with the decompiler printing
the enum name instead of the raw constant (`Global_8817 = _CHAR_VIRTUAL_MP;`),
which is worth knowing when grepping a new build for these indices.

`appDialer` watches exactly those two signals. Each frame it checks for phone
state *dialing* (10) with callee `144`, reads the digits back out of
`DialedNumberArray[owner]`, strips everything that is not a digit and compares
against the registered numbers. On a match it takes over the call from that
point on: it forces the connected state, plays the ring, runs its own
`DialingTimeMs` timer before flipping to *connected*, and repaints the
*DIALING…* / call screens through the same literal-string Scaleform path the
contacts code uses — so the number gets a full custom name and icon. `EndCall`
reproduces the native hang-up sequence, identically to `appContacts`.

The base index of that array is the `DialedNumberArray` key in the version
database. It is the one optional key: a section that omits it simply disables
`appDialer` on that version while contacts, SMS and email keep working. On
every Legacy build from 1.50 to 1.73 it sits exactly **87** above
`LastTxtMsgSenderGlobal`, which is a handy cross-check when adding a version.

## SMS Slot Limits

The SMS array holds **165 slots** (indices 0–164). When all slots are occupied `Send()` returns `-1`. Call `appTextMessage.Delete(slotId)` to free a slot manually if needed.

## Contact Slot Limits

Injected contacts share the character-sheet pool (slots 162–220, minus the reserved 212–214), giving roughly **56 usable slots** across all mods using this library. `AddContact` throws `InvalidOperationException` when the pool is full; call `RemoveContact(slot)` to free one.
