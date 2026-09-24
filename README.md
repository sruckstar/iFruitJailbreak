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

The same two moves — write the game's own data structures, then repaint the
Scaleform — are what let the library add **whole applications** to the phone's
home screen. An app in GTA V is a table row whose launch contract is the name of
a game script, which a C# mod can never satisfy, so iFruit Jailbreak registers
the row for real and intercepts the press instead, drawing its own screen with
the phone's own movie.

## Features

**Messaging**

- Send SMS messages from any built-in GTA V character or company
- Send email notifications with header, body, and sender
- Inject emails into the per-character inbox (persistent)
- Delete injected SMS messages by slot ID
- Safe multi-frame message splitting for long texts (up to 3 × 63 UTF-8 bytes)

**Contacts**

- Add phonebook contacts with a custom name (any length on screen) and a custom icon
- Choose an icon from ~260 always-loaded character textures via `ContactIcon.*`
- Or use ~270 extra pictures from `DialogueIcon.*` (mission dialogue speakers), `HeistCrewIcon.*` (heist crew) and `WebIcon.*` (website/Bleeter profiles) — these are not resident in memory, so the library streams them in automatically (`REQUEST_STREAMED_TEXTURE_DICT`) and releases them when the contact/number is removed
- Control alphabetical placement with a sort key
- Detect when the player calls a custom contact, keep the call "connected", and end it from script
- Remove contacts by slot ID
- No limit on the number of contacts: once the game's ~56 free slots run out, further contacts are drawn into the list by the library ([virtual contacts](#4-virtual-contacts)) and can be called like any other — the game's own contacts are never touched
- Survives ScriptHookVDotNet reloads without leaving broken "ghost" contacts behind

**Phone numbers** *(new)*

- Register arbitrary phone numbers the player can dial on the keypad
- Custom name and icon on the *DIALING…* and call screens, like a contact
- Detect when the player dials a number, keep the call "connected", and end it from script
- No slot is consumed — numbers cost nothing from the contact pool

**Phone apps** *(new)*

- Put your own app icon on the phone's home screen, with a name and any of the 62 built-in icons
- Two modes: a bare icon that just reports the press, or a real app that opens a screen of its own
- The app screen is a scrolling list drawn with the phone's own Scaleform - rows with icons, a header and soft keys - and the framework handles navigation and Back
- Hide, move, rename or re-icon any app, including the game's own

**Incoming calls** *(new)*

- Make the phone ring for the player, from a registered caller or any custom contact
- The game's own INCOMING CALL screen, with working **Answer** / **Decline** soft keys
- Callers can stay out of the phonebook entirely, so a number never seen before can call
- Detect answer, decline and missed calls from script, and hang up on your own schedule

**iFruitAddon2 compatibility** *(new)*

- Mods made for [iFruitAddon2](https://github.com/Bob74/iFruitAddon2) (any release, 2.0 – 3.1.1, SHVDN2 or SHVDN3) run unchanged, with no recompilation
- Their contacts go into the game's own phone book, next to everyone else's, instead of a separate phone
- No limit on how many contacts they add together — past the free slots they become virtual contacts too
- Dial delay, busy contacts, bold names and the *Answered* event behave as before
- Shipped in the same archive as a drop-in `iFruitAddon2.dll`: unpack with replace, nothing to rename

## Requirements

| Component | Version |
|---|---|
| .NET Framework | 4.8 |
| ScriptHookVDotNet | 3.x (`ScriptHookVDotNet3.dll`) |
| GTA V Legacy (`GTA5.exe`) | Online 1.50 – 1.73 |
| GTA V Enhanced (`GTA5_Enhanced.exe`) | Online 1.72 – 1.73 |

iFruitAddon2 mods built for ScriptHookVDotNet 2 also need `ScriptHookVDotNet2.dll`, which comes
with every ScriptHookVDotNet 3.x release.

## Installation

**Players:** copy the `scripts` folder from the archive into your GTA V folder. If Windows asks
whether to replace `iFruitAddon2.dll`, choose **Replace** — see [iFruitAddon2 mods](#ifruitaddon2-mods).

**Mod authors:** reference `iFruit Jailbreak.dll` and add `using iFruitJailbreak;` in your script file.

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

// Contact: display name + icon. Returns the contact ID (a slot, or a virtual
// contact once the slot pool is full).
int slot = appContacts.AddContact("Custom Contact", ContactIcon.SocialClub);

// Phone number: digits the player can dial on the keypad + display name + icon.
// Returns an id used to query the call state.
int numberId = appDialer.RegisterNumber("310-2244", "Custom Contact", ContactIcon.SocialClub);

// Incoming call: register a caller (kept out of the phonebook), then ring the
// player whenever you like.
int caller = appIncomingCall.RegisterCaller("Unknown", ContactIcon.Default);
appIncomingCall.StartCall(caller);

// Phone app: an icon on the home screen that opens a screen of your own.
PhoneApp app = appHome.RegisterApp("Maze Bank", PhoneIcon.Save);
app.Menu.AddItem("Balance: $1,250,000", PhoneIcon.Bawsaq);
app.Menu.AddItem("Withdraw $10,000", PhoneIcon.Attachment);
```

Contacts, phone numbers, incoming calls and phone apps each require a per-frame
`Update()` call — see the sections below.

See [WIKI](https://github.com/sruckstar/iFruitJailbreak/wiki) for the full API reference.

## Project Structure

```
iFruit Jailbreak/
├── appContacts.cs          Contact injection, call hijack and Scaleform repaint
├── appDialer.cs            Keypad-dialed phone numbers and their call hijack
├── appHome.cs              Phone applications: home-screen rows and press interception
├── appIncomingCall.cs      Incoming calls: ring the phone and drive answer/decline
├── appMail.cs              Email injection API and feed rendering
├── appTextMessage.cs       Core SMS injection engine
├── Collections.cs          ContactIcon / DialogueIcon / HeistCrewIcon / WebIcon / MessageSender /
│                        MailSender / PhoneIcon / SoftKey constants
├── IconTextures.cs         Streams in non-resident icon texture dictionaries (DIA_/HC_N_/WEB_)
├── PhoneMenu.cs            The app screen: a scrolling list drawn on the phone's Scaleform
├── GlobalsDatabase.cs      Edition + version detection, ifruit_globals download and cache
├── GtaMemory.cs            All global variable indices, resolved from the database
└── GxtInject.cs            GXT label rewriting (long-message path)

ifruit_globals.ini          Global index database - GTA V Legacy
ifruit_globals_enhanced.ini Global index database - GTA V Enhanced
Example.cs                  Usage examples
ExampleApps.cs              Usage examples for phone apps (both variants)
ContactOverflowTest.cs      Test script for virtual contacts (adds contacts past the pool)
DialerProbe.cs              Standalone read-only diagnostic for the dialed-number
                            globals (Legacy 1.73 / b3889 indices, hard-coded)

iFruitAddon2.Compat/        Builds iFruitAddon2.dll - the iFruitAddon2 compatibility layer
tools/ShimContractCheck/    Checks the layer against the original iFruitAddon2 releases
tools/pack-release.ps1      Builds and packs the release archive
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
| `int AddContact(string name, string icon = ContactIcon.Default, bool allOwners = true, int sortKey = -1, bool listed = true)` | Adds a contact and returns its slot ID. `name` is shown in full on screen. `icon` is a character texture name — use `ContactIcon.*`. `allOwners` makes the contact visible for all three protagonists; `false` adds it only for the current one. `sortKey` controls alphabetical position (`-1` uses `DefaultSortKey`). `listed = false` keeps the contact out of the phonebook (it can still call the player — see [Incoming calls](#incoming-calls)); unlisted contacts always need a real slot. When the slot pool is full the contact becomes a [virtual contact](#4-virtual-contacts) instead, and its ID is not a slot — every other method still accepts it. Throws if the icon name is too long, or if the pool is full and `UseVirtualContacts` is `false`. |
| `void RemoveContact(int slot)` | Removes a contact previously added by this session and frees its slot. |
| `bool IsVirtualContact(int contact)` | `true` when `AddContact` returned a [virtual contact](#4-virtual-contacts) — one drawn by the library rather than stored in a char-sheet slot. |
| `bool UseVirtualContacts` | Default `true`. Set to `false` to make `AddContact` throw when the pool is full, as before. |
| `void Update()` | **Call every frame.** Runs the call state machine and repaints the phonebook/DIALING/call screens. |
| `bool JustConnected(int slot)` | `true` for one frame, when a call to `slot` transitions to connected. |
| `bool IsInCall(int slot)` | `true` while the call to `slot` is connected. |
| `bool IsDialing(int slot)` | `true` while the call to `slot` is still ringing. |
| `void EndCall()` | Ends the active hijacked call and returns the phone to the home screen. |
| `void SweepStalePoolSlots()` | Clears leftover data and orphaned iFruit slots from the pool. Never touches game or live custom contacts. Safe to call before adding contacts. |
| `string GetContactName(int slot)` / `string GetContactIcon(int slot)` | Name and icon texture of a contact (slot or virtual). For a slot not added by this session they are read from the char sheet; an empty slot gives `""` / `ContactIcon.Default`. |
| `void RepaintContactList()` | Forces an immediate phonebook repaint. Rarely needed — `Update()` does this automatically. |
| `ContactIcon.*` | ~260 always-loaded character texture constants (e.g. `Michael`, `Lester`, `SocialClub`, `Default`). |
| `DialogueIcon.*` / `HeistCrewIcon.*` / `WebIcon.*` | ~270 extra picture constants (mission dialogue speakers, heist crew, website/Bleeter profiles). These texture dictionaries are not resident: `AddContact`/`RegisterNumber` stream them in automatically and release them on `RemoveContact`/`UnregisterNumber`. |
| `void SetDialTimeout(int slot, int milliseconds)` | How long `slot` rings before it picks up, overriding `DialingTimeMs` for that contact alone. `0` answers at once; a negative value removes the override. |
| `void SetBusy(int slot, bool busy)` | A busy contact rings as usual, then shows *BUSY* with the engaged tone for five seconds and hangs up. `JustConnected` never fires for it. |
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

## Incoming calls

The other two modules are *reactive*: the player dials, and the mod takes over
the call the game was about to place. An incoming call has no player action to
react to, so `appIncomingCall` drives the phone itself — it raises the game's
own "a call is coming in" flag and hands the game a caller to draw, which gets
the stock INCOMING CALL screen and its **Answer** / **Decline** soft keys for
free. See [How it works](#incoming-calls-1).

A caller is a character-sheet slot. Either register one with `RegisterCaller`
— which takes a slot but leaves it **unlisted**, so the caller can ring without
ever appearing in the phonebook — or pass a slot straight from
`appContacts.AddContact` to have an existing custom contact call the player.

### Usage

```csharp
using GTA;
using iFruitJailbreak;

public class IncomingCallExample : Script
{
    private int _caller = -1;
    private int _hangUpTime = 0;

    public IncomingCallExample()
    {
        // Not in the phonebook - it only ever shows up on the call screen.
        _caller = appIncomingCall.RegisterCaller("Unknown", ContactIcon.Default);

        Tick += OnTick;
        KeyDown += OnKeyDown;
    }

    private void OnKeyDown(object sender, System.Windows.Forms.KeyEventArgs e)
    {
        // Ring the player. Returns false if a call is already up or the
        // player cannot take one right now.
        if (e.KeyCode == System.Windows.Forms.Keys.F9)
            appIncomingCall.StartCall(_caller);
    }

    private void OnTick(object sender, System.EventArgs e)
    {
        // Required every frame: runs the incoming-call state machine.
        appIncomingCall.Update();

        if (appIncomingCall.JustAnswered(_caller))
        {
            _hangUpTime = Game.GameTime + 8000;
            GTA.UI.Screen.ShowSubtitle("Unknown: we need to talk.");
        }

        if (appIncomingCall.JustDeclined(_caller))
            GTA.UI.Screen.ShowSubtitle("You declined the call.");

        if (appIncomingCall.JustMissed(_caller))
            GTA.UI.Screen.ShowSubtitle("Missed call from Unknown.");

        // On the call - end it on our schedule.
        if (appIncomingCall.IsInCall(_caller) && Game.GameTime > _hangUpTime)
            appIncomingCall.EndCall();
    }
}
```

> Ring only when the player can actually take the call. `StartCall` already
> refuses while another call is up (the mod's or the game's), during a cutscene
> and when the player is dead, returning `false` rather than fighting the game
> for the phone. If losing the call is not acceptable, test `CanStartCall()`
> first and retry on a later frame.

Each module keeps its own state and needs its own `Update()` call. A caller
registered here occupies a contact slot, so it counts against the same pool
described under [Contact Slot Limits](#contact-slot-limits).

### API

| Member | Description |
|---|---|
| `int RegisterCaller(string displayName, string icon = ContactIcon.Default)` | Takes a contact slot for a caller and leaves it unlisted, so it never shows in the phonebook. Returns the slot, which identifies the caller everywhere else here. Throws `ArgumentException` if `displayName` is empty or `icon` is too long; throws `InvalidOperationException` if the contact pool is full. |
| `void RemoveCaller(int slot)` | Releases a caller from `RegisterCaller` and frees its slot, hanging up first if it is on the call. A slot that came from `AddContact` is left alone — remove that with `appContacts.RemoveContact`. |
| `bool StartCall(int slot)` | Makes the phone ring for `slot` — a caller from `RegisterCaller` or a contact from `appContacts.AddContact`. Returns `false` when the call cannot start: a call is already up, the player cannot take one, or the slot is unknown. |
| `bool CanStartCall()` | Whether `StartCall` would be able to ring right now. |
| `void Update()` | **Call every frame.** Runs the incoming-call state machine. |
| `bool IsRinging(int slot)` | `true` while the phone is ringing for `slot`. |
| `bool IsInCall(int slot)` | `true` while the answered call to `slot` is up. |
| `bool JustAnswered(int slot)` | `true` for one frame, when the player answers. |
| `bool JustDeclined(int slot)` | `true` for one frame, when the player declines. |
| `bool JustMissed(int slot)` | `true` for one frame, when the call rings out unanswered. |
| `void EndCall()` | Hangs up whatever is in progress — ringing or connected — and returns the phone to the home screen. |
| `int RingTimeMs` | How long the phone rings before the call counts as missed (default `15000`). |
| `bool MissedCallTimeout` | Whether an unanswered call hangs up on its own after `RingTimeMs` (default `true`). Set `false` to ring until answered, declined or ended from script. |

---

---

## Phone apps

The other modules add data to apps the game already has. `appHome` adds the app
itself: an icon on the phone's home screen, with a name, that belongs to your
mod.

An app in GTA V is a row in a global table — a name, a screen position, an icon
and **the name of the game script to launch**. That last field is the entire
launch contract: the phone does `REQUEST_SCRIPT` and `START_NEW_SCRIPT` on it,
so a C# script can never *be* an app the way `appTextMessage` is. `appHome`
registers the row for real (the icon and its name are genuine) and then takes
the screen over the moment the icon is pressed, before the game gets anywhere.
See [How it works](#phone-apps-1).

Two ways to use it, for the two things a mod usually wants:

**1. Just an icon.** `RegisterIcon` gives you a home-screen icon and a name, and
tells you when it was pressed. Nothing is drawn on the phone and the phone
closes itself, so your mod is free to do whatever it likes — start a mission,
open its own NativeUI menu, toggle a setting.

**2. A real app.** `RegisterApp` also hands back a `PhoneMenu`: a scrolling list
of rows, each with an icon and a line of text, drawn with the phone's own
Scaleform movie, with a header and soft keys. The framework paints it, moves the
highlight, handles **Back**, and reports which row the player picked.

### Usage

```csharp
using GTA;
using iFruitJailbreak;

public class PhoneAppExample : Script
{
    private PhoneApp _panic;   // variant 1: icon only
    private PhoneApp _bank;    // variant 2: a real app

    public PhoneAppExample()
    {
        Tick += OnTick;

        // Never leave a row or a rewritten label behind on unload.
        Aborted += (s, e) => appHome.Shutdown();
    }

    private void OnTick(object sender, System.EventArgs e)
    {
        if (_panic == null && appHome.Supported)
        {
            _panic = appHome.RegisterIcon("Panic", PhoneIcon.Sniper);

            _bank = appHome.RegisterApp("Maze Bank", PhoneIcon.Save);
            _bank.Menu.AddItem("Balance: $1,250,000", PhoneIcon.Bawsaq);
            _bank.Menu.AddItem("Withdraw $10,000",    PhoneIcon.Attachment);
            _bank.Menu.AddItem("Find a branch",       PhoneIcon.Location);
        }

        // Required every frame: watches for the press and draws the screen.
        appHome.Update();

        // Variant 1: the press is the whole API.
        if (_panic != null && _panic.JustOpened())
            GTA.UI.Screen.ShowSubtitle("~r~Panic button pressed!");

        // Variant 2: answer the selection; the framework did the rest.
        if (_bank != null && _bank.Menu.JustSelected(out int row))
        {
            switch (row)
            {
                case 0: GTA.UI.Screen.ShowSubtitle("Balance: ~g~$1,250,000"); break;
                case 1: Game.Player.Money += 10000; break;
                case 2: _bank.RequestClose(); break;   // close it ourselves
            }
        }
    }
}
```

> Check `appHome.Supported` before registering. The app-table indices are
> optional in the version database, so on a game version whose section omits
> them every call here is a no-op instead of a write into the wrong memory —
> see [Version support](#version-support-automatic). They are currently filled
> for **GTA V Legacy 1.73** only.

Like the other modules, this one keeps its own state and needs its own
`Update()` call. Up to **six** apps can be registered at once (six free table
rows), and nine icons fit on a home-screen page.

### API

#### `appHome`

| Member | Description |
|---|---|
| `bool Supported` | Whether the running game version has the app-table indices. Everything here is a no-op when it is `false`. |
| `PhoneApp RegisterIcon(string name, int icon, int position = -1, int page = 1)` | Adds an icon that does nothing on its own — watch `PhoneApp.JustOpened()`. `icon` must be one of `PhoneIcon.HomeScreenIconList()` — the home-screen tile has artwork only for the icons the game itself uses there, and any other id draws a blank or stale tile; `position` is a home-screen cell 0-8, or -1 for the first free one. Returns `null` when the version is unsupported or no row/cell is free. Throws `ArgumentException` on an empty name, `ArgumentOutOfRangeException` on a bad icon, position or page. |
| `PhoneApp RegisterApp(string name, int icon, int position = -1, int page = 1)` | The same, but the returned app carries a `Menu` to fill with rows. |
| `void Remove(PhoneApp app)` | Takes the icon off the home screen and gives its row and text label back, closing its screen first. |
| `void Update()` | **Call every frame.** Watches for the press, draws the open app's screen and reads its input. |
| `void Shutdown()` | Gives every row and borrowed label back. Call it from `Aborted` so a reloaded script leaves no dead icon behind. |
| `PhoneApp OpenApp` | The app whose screen is up right now, or `null`. |

#### `PhoneApp`

| Member | Description |
|---|---|
| `bool JustOpened()` | `true` for one frame, when the player pressed this app's icon. Clears itself. |
| `PhoneMenu Menu` | The app's screen, or `null` for one registered with `RegisterIcon`. |
| `bool IsOpen` | `true` while this app owns the phone screen. |
| `void RequestClose()` | Hands the screen back to the phone on the next `Update()`. |
| `bool KeepPhoneOpen` | For an icon-only app: set it `true` in the frame the press is handled to keep the phone up instead of closing it. Ignored when there is a menu. |
| `bool Rename(string name)` | Renames the app, and its menu header. The name is pushed to the phone as literal text, so it is not limited by the borrowed label's length. Returns `false` only on an empty name. |
| `void MoveTo(int position, int page = 0)` | Moves the icon to another cell, and page when given. |
| `void SetIcon(int icon)` | Changes the home-screen icon. |
| `void SetVisible(bool visible)` | Hides or shows the icon without giving the row up. |
| `int Slot`, `int Icon`, `int Position`, `int Page` | What the app was registered with. |

#### `PhoneMenu`

| Member | Description |
|---|---|
| `PhoneMenuItem AddItem(string text, int icon = 0)` | Appends a row and returns it. `icon` is a `PhoneIcon.*` id, or 0 for a row with no icon. |
| `void RemoveItem(PhoneMenuItem item)` / `void Clear()` | Removes one row / all of them. |
| `bool JustSelected()` / `bool JustSelected(out int index)` | `true` for one frame, when the player picks a row. Clears itself. |
| `bool JustBackedOut()` | `true` for one frame, when the player presses **Back**. |
| `bool CloseOnBack` | Whether **Back** closes the app (default `true`). Set `false` to handle it yourself — for a menu with sub-screens. |
| `int SelectedIndex` / `PhoneMenuItem SelectedItem` | The highlighted row. Settable. |
| `string Header` | The title across the top. Defaults to the app's name. |
| `void SetSoftKey(int button, int label)` | Sets one of the three soft keys: `button` 1 = left, 2 = middle, 3 = right; `label` is a `SoftKey.*` id. |
| `void Refresh()` | Repaints on the next frame. Needed after changing a row's `Text` or `Icon` in place — adding and removing rows already does it. |
| `IReadOnlyList<PhoneMenuItem> Items` | The rows, in draw order. |

#### `PhoneMenuItem`

| Member | Description |
|---|---|
| `string Text` | The row's text. |
| `int Icon` | A `PhoneIcon.*` id, or 0 for none. |
| `string Name` | The app's name, as shown above the highlighted icon. |
| `bool Enabled` | Whether the row can be picked (default `true`). A disabled row is still drawn and scrolled past. |
| `object Tag` | Anything you want to keep with the row. |

#### `PhoneIcon` / `SoftKey`

`PhoneIcon` holds all 62 icons the phone's Scaleform movie can draw, by name —
`Camera`, `TextMessage`, `Email`, `Call`, `Bawsaq`, `Checklist`, `Trackify`,
`Location`, `Bennys`, `Vinewood` and so on. `SoftKey` holds the 20 soft-key
labels: `Select`, `Back`, `Call`, `HangUp`, `Open`, `Reply`, `Delete`, `Yes`,
`No`, `Sort`, `Website` and the rest. Both have an `IsValid(int)`.

---

## iFruitAddon2 mods

Many existing mods add their phone contacts through **iFruitAddon2**. iFruit Jailbreak ships a
replacement `iFruitAddon2.dll` that such mods load instead of the original — they keep working
without being rebuilt, and their contacts land in the real phone book next to everyone else's.

### Installing

The archive contains two libraries:

```
scripts/iFruit Jailbreak.dll
scripts/iFruitAddon2.dll        <- the compatibility layer
```

The layer already carries the original's file name, so unpacking the archive **with replace**
swaps out an installed iFruitAddon2 — nothing needs renaming or deleting. Players who have no
iFruitAddon2 mods lose nothing by having it.

If another mod's archive later puts the original `iFruitAddon2.dll` back, iFruit Jailbreak shows
a notification with the path of that file; unpack iFruit Jailbreak again to restore the layer.
With a mod manager (Vortex etc.), let iFruit Jailbreak win the `iFruitAddon2.dll` conflict. Keep
only **one** `iFruitAddon2.dll` anywhere under `scripts/`: ScriptHookVDotNet searches subfolders
too, and a second copy may be picked up instead.

### What carries over

| iFruitAddon2 | With iFruit Jailbreak |
|---|---|
| `Contacts.Add` / `Remove` / `Clear` | Contact added to / removed from the phone book (within one frame); past the free slots it becomes a [virtual contact](#4-virtual-contacts), listed after the game's contacts |
| `Name`, `Icon`, `Bold` | Name and picture in the phone book and on the call screen; bold as before |
| `DialTimeout` | Rings that long before answering; `0` answers at once |
| `Active = false` | Rings, then *BUSY* with the engaged tone |
| `Answered` event | Raised when the call connects |
| `Close()` / `Close(timer)` | Hangs up the mod's call and puts the phone away |
| `contact.EndCall()` | Cancels a call that is still ringing |
| `Handle`, `DisplayCallUI` | Work on the game's phone |
| Wallpaper, soft-key icons and colours, `SetTextHeader` | Accepted and ignored — the phone keeps its look |
| `contact.Call()` from a mod | Not supported yet (the player calls from the phone book as usual) |

Contacts of a mod that stops calling `Update()` for three seconds (for example because it
crashed) leave the phone book, and come back when it resumes. The layer logs what it does —
which mods use it, every contact it adds or removes, and any problem — to
`scripts/iFruitAddon2.Jailbreak.log`. If iFruit Jailbreak is missing or the game version is not
supported, the layer switches itself off with a notification: the mods keep running, only
without their contacts.

Contacts from iFruitAddon2 mods and from mods using iFruit Jailbreak directly share the same
slots; there is no cap on their total, because the overflow goes to virtual contacts (see
[Contact Slot Limits](#contact-slot-limits)). Only if some mod turns `appContacts.UseVirtualContacts`
off does a contact that finds no free slot wait: the layer logs it and retries every few seconds.

Known limit: a mod built against exactly iFruitAddon2 **2.0.0** that reads `CustomiFruit.Handle`
will not load, because that one release had it static.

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

#### 4. Virtual contacts

The contact list on screen is not limited the way the char-sheet pool is: the phone's `CONTACTLIST` movie takes as many rows as it is sent and creates them lazily as the player scrolls. So once the pool is full, `AddContact` returns a **virtual contact** — an ID above `0x10000` that owns no slot — and the library appends its rows **after the last row the game built**, sorted among themselves by `sortKey`. The game's own rows (every story contact, including ones unlocked later in the story) are never moved, redrawn or remapped: virtual contacts always come last.

Those rows cannot be selected the game's way. appcontacts turns the selected row into a contact through its row map, but any row at or past its own contact count goes down its online-players branch instead. So the library watches the highlighted row itself (`GET_CURRENT_SELECTION`, re-asked after every navigation press or view change, and never trusted until then), and when the player presses select on a virtual row it starts the call itself — before appcontacts sees the press, or, if appcontacts got there first in that frame, straight out of the screen it opened. A press on one of the game's rows is always left to the game.

The call goes through a single **proxy slot**: the last free pool slot is kept back as soon as the pool runs out, left *unlisted* (so the game never shows or counts it), and dressed with the name and picture of whichever virtual contact is being called. Everything else — `JustConnected`, `SetBusy`, `SetDialTimeout`, `appIncomingCall.StartCall` — works on virtual contacts exactly as on slots.

Virtual rows are left out entirely while a mission uses the contact list for a pick (cellphone flags bit 9), in the list's other special modes, online, and while the phone is ringing; and a virtual contact cannot be called while a mission only allows one particular contact (the optional `CallLockContactGlobal` database key).

#### 5. Surviving script reloads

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

### Incoming calls

Contacts and keypad numbers are hijacks of a call the player starts. An
incoming call has nothing to hijack, so it has to be started — and the game
turns out to keep a single flag for exactly that. The phone-state global lives
one slot *above* `PhoneOwnerIndex` because both are fields of the same script
struct; the word one slot *below* it is that struct's base, and it doubles as
the "a call is coming in" flag. Both `cellphone_controller` and `appcontacts`
branch on it in phone state 9:

```c
// cellphone_controller.c / appcontacts.c, state 9 (in call)
if (Global_21648 == 1)   // incoming
{
    // INCOMING CALL screen: layout 2, status CELL_217
    ...
    if (Global_21637)
    {
        func_170(Global_21630, "SET_SOFT_KEYS", 2f, 1f, 5f, ..., "CELL_203", ...);  // ANSWER
        func_170(Global_21630, "SET_SOFT_KEYS", 3f, 1f, 6f, ..., "CELL_204", ...);  // DECLINE
    }
}
else if (Global_23023 == 4 || Global_23023 == 3)
{
    // outgoing: layout 3, status CELL_211 (DIALING) / CELL_219 (connected)
}
```

The useful detail is that **no script in the game ever writes `1` into it** —
every write found in the decompiled scripts sets it back to `0`. Only the
engine raises it, when a native starts a call. So writing it directly is what
makes the phone ring for a caller the game knows nothing about, and because
both consumers only ever compare it against `1` it is a plain flag, not an
index — no database key is needed for it.

`StartCall` therefore does three writes: the callee slot into
`ContactInvolvedInCall`, `1` into the incoming-call flag, and phone state `9`.
From there the game draws its own INCOMING CALL screen and soft keys, and the
mod only repaints the caller's name and picture through the same literal-string
Scaleform path the contacts code uses — which is what allows a custom name
longer than the 15-character label field, exactly as for contacts.

Answering is the same flag in reverse: clearing it flips the game's screen from
INCOMING CALL to a connected call, soft keys included, without touching the
phone state. Declining, missing and `EndCall` all clear the flag *before*
dropping the phone state, because a stale `1` left behind would make the next
call the player places draw as an incoming one.

The **Answer** and **Decline** soft keys are the phone's own select and cancel
controls, so the mod reads those inputs rather than the Scaleform. It checks
the disabled variants too, since the phone disables the frontend controls it
draws over while a call screen is up.

A caller has to be a character-sheet slot, because that is what
`ContactInvolvedInCall` names and what the game reads the fallback name and
picture from. `RegisterCaller` therefore takes a slot the way `AddContact`
does, but writes the phonebook-presence field as **unlisted** — giving a
caller that has a name and a picture on the call screen yet never appears in
the contact list.

### Phone apps

The icons on the phone's home screen are rows in one global table, stride 15,
35 rows. `cellphone_controller`'s registration function spells the whole layout
out:

```c
// cellphone_controller.c, func_32
void func_32(int app, char* nameGxt, int position, char* scriptName,
             int icon, int page, int f12, int f13, int f14)
{
    StringCopy(&(Global_9509[app /*15*/]), nameGxt, 16);        // f_0..f_3: GXT KEY
    Global_9509[app /*15*/].f_4  = position;                    // 0..8, -99 = hidden
    StringCopy(&(Global_9509[app /*15*/].f_5), scriptName, 16); // f_5..f_8
    Global_9509[app /*15*/].f_9  = GET_HASH_KEY(scriptName);
    Global_9509[app /*15*/].f_10 = icon;
    Global_9509[app /*15*/].f_11 = page;                        // 1 or 2
    ...
}
```

The row index is a stable app id, not a screen position (Contacts = 0,
Messages = 1, Camera = 3, Trackify = 17), and rows **6, 8, 12, 18, 19 and 22**
are written by no script in any decompile checked — which is where a mod's app
goes. Registration is not per-frame either: the table is rewritten only when the
controller starts and when an app is opened programmatically, so a row written
here survives the player going into an app and back.

**The one hard constraint is `f_5`.** Launching an app is literally
`REQUEST_SCRIPT` + `START_NEW_SCRIPT` on that string, so an app can only ever be
a real `.ysc` in `script.rpf`. Name a C# script there and the phone waits
forever on a blank loading screen. `appHome` is therefore reactive, like the
contacts and keypad modules: the row is registered for real, `f_5` names a
script that deliberately does not exist, and the press is intercepted.

Catching the press is exact, because the game hands the answer over. The icon
handler lives in `cellphone_flashhand`, not the controller — the controller
writes the position→app map but never reads it back:

```c
// cellphone_flashhand.c, func_51 - condensed
iLocal_70    = GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT(iLocal_71); // highlight
Global_21613 = Global_10011[iLocal_70];   // position -> app index
...
Global_21610.f_1 = 7;                     // phone state: "in an app"
REQUEST_SCRIPT(&(Global_9470[Global_21613 /*15*/].f_5));
SET_BIT(&Global_9463, 23);                // "an app script is loading"
```

`Global_21613` is a field of the same struct as the phone state, three words
above `PhoneOwnerIndex` on every build checked — the same kind of derived index
as the incoming-call flag one word below it, so it needs no database key.
Reading it is how `appHome` knows *which* icon was pressed even with several
mod icons on screen, without asking the movie for the selection itself.

Bit 23 is the catch. It is cleared only once `HAS_SCRIPT_LOADED` comes back
true, and the script named in a mod's row never loads — so it would stay up
forever, and it gates both the handler that opens any other app and the branch
that returns from one. **`appHome` clears it itself**; that is not an
optimisation but the condition for the phone continuing to work at all. What it
does *not* have to worry about is a timeout: the `case 7` that looks like one is
nested inside `if (button pressed)`, and the timer difference in it is
debouncing, the same trick `appcontacts` and `appcamera` use.

Drawing is possible at all because apps have no movie of their own — they write
into the controller's, through the shared handle in
`PhoneScaleformHandleGlobal`. Unpacking `cellphone_ifruit.gfx` settles what can
be drawn into it: the movie's `componentArray` maps every view number to a
screen, and view **13** turns out to be a general-purpose list rather than
anything settings-specific. Its class reads exactly two things per row — an icon
number and a string — shows five rows at a time and runs its own scrollbar:

```
SET_DATA_SLOT_EMPTY(13)
SET_DATA_SLOT(13, row, icon, <text>)   for each row
DISPLAY_VIEW(13, highlightedRow)       the movie scrolls to keep it in view
SET_HEADER(<title>)
```

That is the whole of `PhoneMenu`. The same file also settles the icon set: the
movie's `IconLabels` lists ids **1 to 62** with no gaps, each with a name, which
is what `PhoneIcon` mirrors — so no in-game brute-forcing was needed.

The app's name is a GXT **key** in the table, not text, so `appHome` borrows a
label (`CELL_220`…`CELL_225`), rewrites it with `GxtInject.Overwrite` and
restores it on `Shutdown`. A quirk worth knowing: the home screen has no text
field under the icons at all — `HOMEMENU` takes the name of the *highlighted*
tile only and passes it to `SET_HEADER`, which is why exactly one app name is
visible at a time, at the top.

Up and down, select and back are read as the phone's own controls, including
their disabled variants, for the same reason the call screens do it — the phone
disables the frontend controls it draws over.

## SMS Slot Limits

The SMS array holds **165 slots** (indices 0–164). When all slots are occupied `Send()` returns `-1`. Call `appTextMessage.Delete(slotId)` to free a slot manually if needed.

## Contact Slot Limits

Injected contacts share the character-sheet pool (slots 162–220, minus the reserved 212–214), giving roughly **56 usable slots** across all mods using this library (fewer on older game versions, which scan fewer char sheets). Contacts added through the [iFruitAddon2 layer](#ifruitaddon2-mods) count against the same pool. Once the pool runs out, one slot is kept as the proxy and every further listed `AddContact` returns a [virtual contact](#4-virtual-contacts), which has no fixed limit: virtual contacts are listed after the game's own contacts, sorted among themselves by `sortKey`, and are hidden while a mission uses the contact list to pick someone. Callers from `appIncomingCall.RegisterCaller` (and `AddContact` with `listed = false`) still need a real slot and throw `InvalidOperationException` when none is left; so does `AddContact` with `UseVirtualContacts = false`.
