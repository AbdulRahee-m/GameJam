# Operation: Cheat Sheet — Working Plan v2

*Supersedes `Operation_Cheat_Sheet_48_Hour_Development_Plan.pdf` as the plan of record.
The PDF was written before any code existed. This one is written against the build.*

> **The cheating mechanics themselves now live in [CHEAT_SYSTEMS.md](CHEAT_SYSTEMS.md)** — the
> full method list, the bribery and betrayal economy, the phone, the mirrors, and the per-day
> randomisers that keep runs fresh. This document keeps the schedule and the replay loop.

**Tagline (unchanged, still the best thing in the PDF):**
*You had 12 years to study. You chose 2 minutes to prepare.*

---

## 0. The one-paragraph thesis

The build has already overshot the PDF everywhere except two cheating methods. We are **not**
cutting it back to the PDF's scope, and we are **not** adding a new system layer on top. The
remaining work is: (a) take back the two PDF mechanics we skipped, because they are genuinely
the funniest two, and (b) fix the one thing neither plan ever addressed — **there is no reason
to press play a second time.** Everything below is ordered by how much it serves that second run.

---

## 1. Where the two plans actually stand

| Area | PDF plan | What is in the build | Verdict |
|---|---|---|---|
| Platform | Unity, Windows .exe | Unity 6000.3, URP, **WebGL** | Build wins — hackathon rule |
| Camera | Angled top-down | First-person + minimap | Build wins — peeking only reads in first person |
| Map | 1 classroom + corridor + office + bathroom | Lobby, Corridor, Library, Science Lab, Washroom, Class 102, Lounge, Principal's Office, Exam Hall | Build wins, already built |
| Timers | 120s prep / 180s exam | 300s prep (90s chime) / 35s bell rush / 160s exam | **Keep 300/160, but see 3.1** |
| NPCs | 1 teacher, 3–4 students | 27 NPCs, 10 VRM avatars, 10 ElevenLabs voices | Build wins |
| Exam content | 5 hand-written questions, 4 options | 5 theories x 10 questions, 8 dealt per run, 3 options, 50 textbook passages | Build wins |
| Answer input | Click an option | MCQ paper on `[P]`, pick a box, then *ink it in* over 1.35s | Build wins — the ink timer is the tension |
| Cheat methods | 5 | 7 prep favours + mirror slips + Kai tipping + peek L/R + under-desk book | Build wins on count, **loses 2 by name** |
| Suspicion | 0–100, 3 levels, 3 warnings = caught | `SuspicionPercent` + dwell/noise detection, 1 warning then caught | Build wins — harsher, better |
| Endings | 3 (Genius / Barely / Humiliation) | S/A/B/C/F plus 5 distinct fail headlines | Build wins |
| Replay | not addressed | `[R]` early bell, same-seed Retry, New Paper | **Plumbing exists, payoff missing** |

**The two things the PDF has that the build does not:**

1. **Bribe the genius** — `CheatTool.BribedGenius` exists in the enum. No prep interaction, no exam effect.
2. **Sneezing kid** — `CheatTool.RecruitedSneezer` exists in the enum. No prep interaction, no exam effect.

They were not dropped for a reason. They were deferred twice and never picked back up.

---

## 2. What we are deliberately *not* doing

So nobody reopens these:

- Not cutting the school to one classroom. It is built, lit, and populated.
- Not moving to 120s/180s. Section 3.1 gets the PDF's pacing without the cut.
- Not going to 4 answer options. Three boxes with one *plausible* distractor is harder than four
  with three obvious ones — the BANANA question's `1.00 peels` is the figure the textbook
  explicitly rejects, so skimming still gets you killed.
- Not switching to a numeric 3-warning suspicion ladder. One warning then caught is scarier.
- Not a Windows build. WebGL is the delivery target.
- Not real mirror reflection physics. The PDF already cut this and it was right.

---

## 3. The work, in priority order

### Tier 1 — Make the second run happen (~5h)

This is the whole ballgame. A full run is currently **~9 minutes** (300 + 35 + 160 + cutscenes +
results). Nobody plays a 9-minute game twice unless run 2 is shorter *and* counts for something.
Both halves of that are cheap, because `SkipPrepToBell()` and `RetryThisPaper()` already exist.

**3.1 — Bell Bonus: pay the player for ending prep early** · ~1.5h

`[R]` already ends prep at any moment and gives you **nothing** for it. Convert unused prep
seconds into marks: `+0.05/sec`, capped at `+10`. Show it live in the corner during prep
("BELL BONUS +7.4") so the number is visibly bleeding away while you dither in the library.

This is the answer to the 120-vs-300 argument. Run one takes the full 300 because you do not know
the school yet. Run four takes 90 because you know exactly which shelf the SOCK textbook is on.
The PDF's pacing arrives on its own, as mastery, instead of as a timer that punishes new players.

Files: `GameFlowManager.cs` (track `PrepSecondsUnused`), `ExamRunSummary`, `ObjectiveHUD.cs`, `ResultsReportCardUI.cs`

**3.2 — The Permanent Record** · ~2h

A `PermanentRecord.cs` backed by `PlayerPrefs`, surfaced on the start menu and the results card:

- **Exam Day #N** — increments every completed run. Gives the run a name.
- **Transcript: 5 theory slots**, each showing your best grade or a dash if never sat.
  Four of the five are blank after run one. That blankness is the hook.
- **Streak** — consecutive passes, resets on an F.
- **Expulsions** — lifetime count of caught-red-handed runs, worn as a badge.

The five theories are already five reasons to replay. Right now nothing tells the player they exist.

Files: new `Assets/Scripts/Gameplay/PermanentRecord.cs`, `ResultsReportCardUI.cs`, `StartMenuUI.cs`

**3.3 — No menu between runs** · ~0.5h

Add **"Next Exam Day [SPACE]"** to the results card: rolls a fresh seed, prefers a theory you have
not passed yet, and drops you straight into the corridor. Keep Retry and New Paper as they are.

Files: `ResultsReportCardUI.cs`, `GameFlowManager.cs`

**3.4 — The invigilator learns your face** · ~1h

Exam Day 1–2 normal. Day 3–5 the invigilator dwells a little longer per sweep. Day 6+ they open
with a line about your record. Three tiers, one float, hard cap — enough that day 7 feels
different without becoming unwinnable.

Files: `InvigilatorAI.cs`, driven by `PermanentRecord.ExamDay`

### Tier 2 — The cheat systems

Superseded in detail by [CHEAT_SYSTEMS.md](CHEAT_SYSTEMS.md) §7, which expands this from the
PDF's two missing methods into the full set (phone, mirrors with a focus minigame, the bribery
and betrayal economy, tap code, the answer-key heist) plus the per-day randomisers. The two
items below are Wave 2 of that document and the summaries still hold.

**3.5 — Recruit the sneezer** · ~2h · *highest fun-per-hour item in this document*

- **Prep:** Science Lab — a pepper shaker among the reagents. Give it to a corridor student
  (new `PrepInteractionKind.RecruitSneezer`). They agree enthusiastically and far too loudly.
- **Exam:** every 20–35s they sneeze. The invigilator drops into the existing `Distracted` state
  for ~5s. **Telegraph it** — a quiet `snff... snff...` two seconds before, so the player learns
  to hold a peek until the sneeze lands.

This is the single best structural addition, because it gives the 160 seconds a **beat**. Right
now the exam is a flat anxiety plateau. With this it becomes a rhythm you learn to ride, and
riding it is what makes someone say "one more".

Files: `PrepInteractable.cs`, `CheatInventory.cs`, `ExamPhaseController.cs`, `InvigilatorAI.cs`, `AudioManager.cs`

**3.6 — Bribe the genius** · ~2h

- **Prep:** Principal's Office — the performance register (the PDF's idea, and the register fits
  the room we already built) names the top student. Then find and pay them. It costs a favour you
  were going to use elsewhere, which is the point.
- **Exam:** `[G]`, once per run. They angle their paper for 6s. You get the *textbook passage* for
  one unanswered question — **not the box**. Same rule as the book: knowledge, never the answer.
- Visibly cheating while it is up. Reuses the `KaiFavorState` plumbing.

Files: `PrepInteractable.cs`, `CheatInventory.cs`, `ExamPhaseController.cs`, `ExamPaperUI.cs`

### Tier 3 — Polish that sells the clips (~3h)

**3.7 — Close calls should feel like close calls** · ~1h
`CloseCalls` is counted and never shown. On a close call: 0.4s of time dilation, a heartbeat
thump, a `+1 CLOSE CALL` tick. Stealth games are addictive because of the *almost*, and the
almost is currently invisible.

**3.8 — `ObjectiveHUD` still lists the old prep objectives** · ~1h
The slip / book / stash steps work but never appear in the objective list. Straight bug, cheap
fix, and new players currently have no idea the theory loop exists.

**3.9 — Paper Code on the report card** · ~0.5h
Print `DAY 12 · SOCK · SILENT HALL · #48213`. Deterministic seeds are already there, so two people
can sit the identical paper and compare grades. Free leaderboard, no backend.

**3.10 — Verify the 3D book reads on a WebGL canvas** · ~0.5h
Body text is 21px on a world-space page about 0.19 units wide. Untested. May need scaling up.

---

## 4. Remaining schedule

| Block | Work | Milestone |
|---|---|---|
| Hours 0–5 | Tier 1 (3.1 to 3.4) | **A run ends by starting the next one.** Bell bonus live, Permanent Record persists, Exam Day escalates. |
| Hours 5–11 | CHEAT_SYSTEMS Wave 1 — freshness engine | **No two Exam Days are the same.** Daily Notice, facility roster, roster re-roll, principal's laptop rebuilt. |
| Hours 11–17 | CHEAT_SYSTEMS Wave 2 — social cheats | Bribery, betrayal, distractions, the sneezer. The exam has a rhythm. |
| Hours 17–22 | CHEAT_SYSTEMS Wave 3 — the phone | The overpowered cheat that is miserable to use. |
| Hours 22–27 | CHEAT_SYSTEMS Wave 4 — mirrors and the pass | Placed mirrors, focus minigame, the pass as an argument. |
| Hours 27–32 | Wave 5 + Tier 3 polish (3.7 to 3.10) | **Readable, clippable, shippable.** |
| Hours 32–35 | WebGL build, playtest, freeze | No new features past hour 32. |

---

## 5. Definition of done

- [ ] A player who fails on Day 1 is back in the corridor within 5 seconds of seeing their grade.
- [ ] The results card shows something that was not there last run.
- [ ] All seven cheating methods have a prep acquisition and an exam-time effect.
- [ ] The textbook never states an answer box, and the genius never states one either.
- [ ] WebGL build runs, book text is legible, no console errors.
- [ ] A fresh player reaches the exam hall without being told how.

---

## 6. Principles (kept from the PDF, still correct)

- **Preparation is strategy.** Resources you did not prepare cannot be used later. Unchanged.
- **Execution is stealth.** Answers versus getting caught.
- **The world is ridiculous.** Professor Bananstein's 0.84 peels is the tone. Hold it.
- **Knowledge, not answers.** Everything you smuggle in states a *fact*. You still mark the box
  yourself, and you can still mark it wrong. This is the build's best idea and the PDF does not
  have it.
- **Freeze before the final hours.** Two hours of testing and packaging, no exceptions.
