# Operation: Cheat Sheet — Cheat Systems Design (Plan v3)

*The authoritative list of how you cheat, what it costs, and why no two exam days play the same.
Companion to [GAME_PLAN.md](GAME_PLAN.md), which holds the schedule and the replay loop.*

---

## 0. The rule every mechanic obeys

**No passive cheating.** Nothing in this document is "look at a thing and receive an answer."
Every method is a *verb* with a cost, a skill expression, and a way to get caught. If a mechanic
can be executed without the player's hands or attention, it does not belong here.

**Knowledge, not answers.** Books, lounge hints and bribed students give you *facts* in prose.
You still pick the box and you can still pick it wrong. The one exception is the phone, and the
phone is deliberately the most miserable thing in the game to operate.

---

## 1. The run, end to end

```
TEACHER'S ROOM  ─ what is today's theory? ──┐
                                            │
LOUNGE          ─ hints about that theory ──┤
                                            ├─► PREP (300s, leave early for a bonus)
LIBRARY         ─ the theory's textbook ────┤
                                            │
PRINCIPAL'S     ─ who is smart, who betrays ┤
  LAPTOP          and where you sit ────────┘
                                            │
                  stash: bathroom / under desk / planted during the bell rush
                                            │
                                            ▼
                              BELL RUSH (35s) ─► EXAM (160s)
                                            │
                      8 questions, 3 boxes, ink each one in over 1.35s
                                            │
                                            ▼
                                     REPORT CARD
```

---

## 2. The freshness engine

The user requirement is *"every run should feel fresh"*. Four independent dice, rolled per Exam Day.
Freshness does not come from new content — it comes from **the combination you are forced into**.

### 2.1 Theory roulette — ✅ built

One of five theories, eight of its ten questions. Fifty passages already written.
This changes *what you need to know*.

### 2.2 Daily Notice — 🔴 new · the big one

Pinned to the hall door each morning. One modifier per day, drawn from a weighted deck.
This changes *which cheats are viable*, and it is what stops the player settling into one routine.

| Notice | Effect | What it kills | What it rewards |
|---|---|---|---|
| **Bag Sweep** | Bags searched at the hall door; anything *carried* is confiscated | Carrying the book in | Bathroom stash, bell-rush planting |
| **Silent Hall** ✅ | Noise detection doubled | Tap code, phone, paper rustling | Mirrors, visual methods |
| **Open Window** | Corridor noise masks your own | — | Tap code, phone, anything audible |
| **Mixed Papers** ✅ | Neighbours sit different theories | Blind bribing, blind mirrors | Checking the laptop first |
| **Overcast** | Low light; reflections far blurrier | Mirrors | Phone, bribes, book |
| **Substitute Invigilator** | Different patrol, doesn't know your face, but counts heads twice | Routine timing | Distractions, sneezer |
| **Spot Check** | At the 80s mark one random desk is searched | Under-desk stashes | Bathroom stash, memorised answers |
| **Assigned Seating** | Seat locked, laptop swap disabled | Seating manipulation | Everything else |

Two notices can stack from Exam Day 6 onward. *Bag Sweep + Spot Check* is a genuinely hard day
and should feel like one.

### 2.3 Facility roster — 🔴 new

One or two rooms closed each day, posted on the corridor board. Library stocktake. Science lab in
use. Principal actually in her office. You cannot run the same route twice in a row, and the
closures are visible during prep so it is planning, not punishment.

### 2.4 Student roster re-roll — 🔴 new

Grades and disciplinary ratings re-roll every Exam Day. The right person to bribe is never the
same person, so the laptop is worth opening every single run instead of once ever.

---

## 3. The intel layer — four rooms, four different things

| Room | Gives you | Status |
|---|---|---|
| **Teacher's room (Class 102)** | Today's theory, from the slip on the desk | ✅ built |
| **Teachers' lounge** | 2–3 *hints* about the theory — gossip about which questions she likes setting, a marked-up practice sheet, her coffee-stained notes | 🔴 new |
| **Library** | The theory's textbook — ten passages, one per question, none of them naming an answer | ✅ built (5 books) |
| **Principal's laptop** | The student register: average grade **and disciplinary rating**, plus the seating grid | 🟡 partial |

The lounge hints are the cheapest content win in this document. They are text. They narrow the
paper before you have seen it — *"she always opens with the coefficient one"* — so a player who
visits the lounge knows which two of the ten questions to read hardest in the library. That is a
real decision, built from strings.

### 3.1 The principal's laptop — 🟡 needs rebuilding

Currently a one-shot "peek at the exam" favour and a binary A1 ↔ B2 seat swap. It needs to become
the planning screen for the whole run:

**Tab 1 — Student register**

| Student | Average | Disciplinary | Reads as |
|---|---|---|---|
| Maya | 99% | 1 — spotless | Knows everything, will never help you, will report you |
| Kai | 71% | 6 — warnings | Decent answers, takes a bribe, mostly honest |
| Dev | 94% | 9 — suspended twice | Brilliant **and** corruptible. Also the most likely to sell you out |

**The betrayal economy.** Disciplinary rating is the *bribe acceptance* stat and the *betrayal*
stat at the same time. High rating means they take your money. High rating also means that when
the invigilator leans on them, they fold and point at you. So the player's question is never
"who is smartest" — it is **"who is smart enough to be worth it and loyal enough to survive the
pressure"**, and the answer changes every day because the roster re-rolls.

Betrayal does not fire at random. It fires on a *trigger*: the invigilator questions them because
your suspicion crossed a threshold, or because you got a warning, or because the Spot Check
landed on them. The player can always see the risk they took.

**Tab 2 — Seating grid**

Drag yourself onto any free desk in a 4×3 grid. Each desk is scored by three visible factors:

- **Neighbours** — who is within peeking/tapping range, and their averages
- **Sightlines** — which desks you can see a mirror on from here
- **Patrol heat** — how often the invigilator passes, shown as a heat tint

A back-corner seat is cold but has bad sightlines. The middle of the room sees four desks and is
walked past every eleven seconds. This replaces the binary swap with an actual decision, and it
is the single clearest "I planned this run" moment in the game.

---

## 4. The methods

| # | Method | Prep cost | Exam verb | Risk | Status |
|---|---|---|---|---|---|
| 1 | **Textbook smuggle** | Read slip → take book → stash | `[B]` read under desk | Medium (visible) | ✅ built |
| 2 | **Bathroom phone** | Hide phone in cistern | Pass → ads → calls | **Very high** | 🔴 new |
| 3 | **Bribe for answers** | Laptop → pick target → pay | `[G]` they angle their paper | High (betrayal) | 🟡 enum only |
| 4 | **Bribe for distraction** | Laptop → pay a loud one | Fires on a timer | Low | 🔴 new |
| 5 | **The sneezer** | Ice cream from the canteen | Automatic, every 20–30s | Low | 🟡 enum only |
| 6 | **Mirror placement** | Place up to 2 mirrors on desks | Focus minigame | Medium | 🟡 partial |
| 7 | **Seating manipulation** | Laptop seating grid | Passive positioning | None | 🟡 binary |
| 8 | **Washroom pass** | — | Argue your way out | Medium | 🟡 partial |
| 9 | **Tap code** | Agree a code with a bribed neighbour | Listen and count | Medium | 🔴 new |
| 10 | **The answer key** | Needs two distractions stacked | Walk to the front desk | **Extreme** | 🔴 new |
| 11 | **Bell-rush planting** | — (uses the 35s rush) | Pre-placed, immune to Bag Sweep | Low | 🔴 new |
| 12 | **"Sir, is Q4 a typo?"** | — | Raise hand, she re-reads it aloud | Low, burns your hand | 🔴 new |

---

## 5. The new methods, specified

### 5.1 The bathroom phone — 🔴 new

> *Hide a phone in the cistern during prep. It gives you any answer directly. Getting the answer
> out of it is the worst experience in the game.*

This is the only method that hands over a literal answer, so the cost is **operating it**.

**Prep:** find the phone (canteen lost-property / locker bank / under a lounge cushion — location
rotates daily), then hide it in the washroom. If you are still carrying it at the bell on a
**Bag Sweep** day, it is confiscated and the run continues without it.

**Exam:** request a pass, get to the washroom, pull it out of the cistern. Then:

- **Ads.** 2–5 full-screen ads before the answer page loads. Each has a close button at a random
  corner, 14 px, sometimes with a decoy X two pixels away that opens *another* ad. Number of ads
  scales with how many answers you have already pulled this run.
- **Calls.** An incoming call lands on a 12–25s timer. A ringtone starts quiet and **climbs**.
  Decline within ~2.5s and nothing happens. Let it ring and the sound carries down the corridor —
  the invigilator leaves the hall to investigate, and finds you holding a phone.
- **Battery.** 3–4 answers per run, then it dies. You cannot phone the whole paper.
- **Pass clock.** All of this burns your one washroom pass, which you also need for the mirror
  slips and the stash retrieval.

The fantasy is exactly right: the phone *is* the overpowered cheat, and it is awful, and you will
still use it, and you will get caught doing it. It is the best comedy beat available.

### 5.2 Bribe for distraction — 🔴 new

Separate from bribing for answers, and cheaper. Pay a student with a *low* average but a *high*
disciplinary rating — they are useless academically and delighted to cause a scene. During the
exam they drop a pencil case, start an argument, or ask a long stupid question. The invigilator
goes to `Distracted` for 6–8s.

Crucially, **you choose when** by a prep-time instruction: *"do it when she reaches the window"*
or *"do it at the halfway bell"*. So it is a planned window, not a panic button, and planning it
badly is your fault.

### 5.3 The sneezer — 🟡 enum exists, no behaviour

Give a student ice cream during prep. They sneeze every 20–30s for the whole exam, dropping the
invigilator into `Distracted` for ~5s each time.

**Telegraph it.** A quiet `snff... snff...` two seconds before each sneeze. This is the point of
the mechanic: it turns 160 flat seconds into a **rhythm**. You learn to hold a peek, a page turn,
or a mirror read until the sneeze lands. Riding that rhythm is the most repeatable pleasure in the
build, and it costs one audio cue and a timer.

### 5.4 Mirror placement + the focus minigame — 🟡 needs the real version

The washroom mirror-slip read exists. The PDF's actual idea — *place mirrors on other students'
desks* — does not.

**Prep:** place up to two compact mirrors on desks you choose from the seating grid. A mirror on
Maya's desk is worth everything and is also the first thing anyone notices.

**Exam:** look toward a placed mirror and hold `[M]`. You get a small viewport showing that
student's paper, **heavily blurred** — it is across the room, at an angle, in a 4 cm mirror.

The minigame: a focus ring you drive with the mouse wheel while a drift term fights you (your
hands shake, the mirror is not quite square). Hold focus inside the sweet band long enough and the
three boxes resolve. Miss and you have burned the time anyway.

**Modifiers bite here.** `Overcast` widens the blur band. `Mixed Papers` means you might resolve a
perfect image of a question that is not on your paper. A mirror placed on a desk the invigilator
walks past is found and confiscated, and she knows whose handwriting is on the tape.

### 5.5 The washroom pass, properly — 🟡 two fixed excuses today

Currently `[1] may I use the washroom` / `[2] my pen leaked`. It should be an argument you can lose.

The invigilator weighs **plausibility × your record**:

- Time since the exam started — asking at 0:08 is absurd
- How many times you have asked
- Current suspicion
- Whether the excuse fits the fiction *today* — "my pen leaked" only works if your paper has an
  ink blot on it, which the Kai bottle puzzle can actually cause

Four or five excuses, **each usable once per run**, so by your third attempt you are reaching for
the bad one. A refused request costs you suspicion and the invigilator remembers.

### 5.6 Tap code — 🔴 new

Agree a mapping with a bribed neighbour during prep — *you* choose it (1 tap = A, 2 = B, 3 = C, or
invert it to be safe). In the exam, tap the question number with your pencil; they tap back.

You must **count taps by ear** against the room ambience, and every tap you make feeds noise
detection. On `Silent Hall` this is near-suicide. On `Open Window` it is the best method in the
game. Nothing is displayed — if you miscount, you mark the wrong box, and the game will not tell
you that you miscounted.

Quiet, skill-based, and completely different in texture from everything else here.

### 5.7 The answer key — 🔴 new · the heist

The invigilator's folder sits on the front desk. Reading three questions off it takes about 9
seconds of her being away, which **no single distraction provides**. You need to stack the sneezer
with a bribed distraction, or a distraction with the prank remote.

If she turns around, it is not a warning. It is over.

This is the end-game expression of system mastery, and it should be the clip everybody posts.

### 5.8 Bell-rush planting — 🔴 new

The 35-second bell rush is currently just travel time. Let the player use it: tape a note under a
desk, wedge the textbook behind the radiator, stick a mirror on the way to their seat.

Anything planted this way is **immune to Bag Sweep**, because it never went through the door in
your bag. It makes the rush a phase instead of a corridor, and it gives the hardest Notice a
clean counter-play that the player has to discover.

### 5.9 "Sir, is Q4 a typo?" — 🔴 new · free, funny, limited

Raise your hand and challenge a question. She re-reads it aloud to the hall, and in re-reading it
she *emphasises the operative term* — which is the lounge hint, delivered for free, in her voice.

Costs nothing, needs no prep, works maybe twice. The third time she stops reading and starts
watching you. It also burns the hand-raise you need for the washroom pass, so the free option is
never actually free.

---

## 6. Why Day 1 and Day 7 are not the same run

**Day 1 — SOCK theory · Silent Hall · library open**
Read the slip, grab Woolsworth's textbook, stash it in the washroom because carrying it is
obvious. Silent Hall means no tap code and no phone. You take the pass at 0:95, read four
passages, come back and ink six answers from memory.

**Day 7 — PIGEON theory · Bag Sweep + Overcast · library closed for stocktake**
No library, so no textbook — the lounge hints are all the knowledge you get. Bag Sweep means
anything carried is confiscated, so the phone has to be in the cistern before the bell and the
rest gets planted during the rush. Overcast kills the mirrors you were going to place. What is
left is bribery: open the laptop, find someone brilliant enough to be worth it and loyal enough
not to fold, seat yourself next to them, and pay a loud one to cover the hand-off.

Same systems. Nothing in common.

---

## 7. Build order

**Wave 1 — the freshness engine** (~6h) · *do this first; it makes everything else replayable*
- Daily Notice deck + hall-door board + report-card line
- Facility roster (room closures)
- Student roster re-roll with grades **and disciplinary ratings**
- Principal's laptop rebuilt: register tab + seating grid tab
- *Files:* new `DailyNotice.cs`, new `StudentRegistry.cs`, `SeatingChartUI.cs`, `PrepInteractable.cs`, `GameFlowManager.cs`

**Wave 2 — the social cheats** (~6h) · *the bribery economy is the heart of the design*
- Bribe for answers, with betrayal on a visible trigger
- Bribe for distraction, with a player-chosen cue
- The sneezer, with the two-second telegraph
- *Files:* `CheatInventory.cs`, `PrepInteractable.cs`, `ExamPhaseController.cs`, `InvigilatorAI.cs`, `AudioManager.cs`

**Wave 3 — the phone** (~5h) · *one self-contained screen, the biggest single laugh*
- Ad stack with decoy close buttons, incoming calls with a rising ringtone, battery
- *Files:* new `BathroomPhoneUI.cs`, `ExamPhaseController.cs`, `PrepInteractable.cs`

**Wave 4 — mirrors and the pass** (~5h)
- Mirror placement from the seating grid; the focus minigame
- The washroom pass as a real argument with once-per-run excuses
- *Files:* new `MirrorFocusUI.cs`, `ExamPhaseController.cs`, `SeatingChartUI.cs`

**Wave 5 — texture** (~5h)
- Lounge hints (content, mostly strings)
- Bell-rush planting
- Tap code
- "Is Q4 a typo?"
- The answer-key heist

**Wave 6 — freeze** (~3h) · WebGL build, playtest, no new features.

---

## 8. Honest status of what exists today

| Already built | Needs extending | Entirely new |
|---|---|---|
| 5 theories × 10 questions, 8 dealt | Principal's laptop (peek → register + grid) | Daily Notice deck |
| Real MCQ paper, pick-then-ink | Seating (binary swap → 4×3 grid) | Facility roster |
| 50 textbook passages, five library books | Washroom pass (2 excuses → argument) | Disciplinary ratings + betrayal |
| Read-the-slip theory reveal | Mirrors (washroom slips → placed + focus) | The phone |
| Stash in bathroom / under desk | Bribe the genius (enum → behaviour) | Bribe for distraction |
| Invigilator patrol, dwell and noise detection | The sneezer (enum → behaviour) | Tap code |
| Deterministic seeds, same-paper retry | | Bell-rush planting |
| Suspicion, one warning then caught | | Answer-key heist |
| 9 rooms, 27 NPCs, 10 voices | | Lounge hints |

Roughly two thirds of the world and one third of the cheating is done. The missing third is where
all the replay value lives.
