# Brief: report register (The Zille War, a story mod for Suzerain: Kingdom of Rizia)

Every text here belongs to a REPORT: a report filed on a map token (a Rizian city, a foreign country), a General Staff
after-action report, an embassy cable, a police or ministry summary. A first rewrite gave them too much colour and turned some
into storytelling: gestures, scene-setting, characters' feelings, little dramatic beats. Players said the reports now read
like short stories. Your job is to put every one back in the register of the original game's reports, while keeping them
sharp and readable.

## What you receive

- `units.json`: each unit has an `id`, the current `text` (after the first rewrite), the `original` text (before it; same
  facts), the C# call it sits in (`ctx`) and the code just before it (`code_before`).
- `source.cs`: the whole C# file, for context.
- `press_samples.json`: the `reports` list holds real reports from the original game. Match that register exactly.

## How a report reads (match `press_samples.json` -> `reports`)

- Third person, plain and informative, like a civil servant, officer or diplomat writing it down: who, what, where, how many,
  what it means for us. "Local authorities have detained the individuals involved, and the incident has prompted calls for..."
- Short quotes are fine when the original has them, attributed plainly ("the Duke said", "told our ambassador"). No stage
  directions around them.
- An embassy or staff assessment at the end is fine ("Our consul describes the mood as nervous, but not hostile.").
- Dry understatement and a well-chosen word are welcome. Drama is not.

## Remove

- Gestures, props and body language: folders snapped shut, a hand on a shoulder, a pause, a glance, someone "leaning in".
- Scene-setting and atmosphere: weather, light, sounds, the room, "the night", "the air".
- Feelings and inner states the writer could not know, and metaphors or literary flourishes ("bought in blood",
  "a raw nerve", "the war's long shadow").
- Narrative openings ("It began when...", "By the time..."), cliffhangers, moral summaries.

## Hard rules (a checker rejects any unit that breaks them)

1. Keep every fact of `original`: names, places, numbers, dates, money, units, outcomes, who did what, what is conditional.
   Do not add new events, people, numbers or promises; do not drop any.
2. Placeholders like `<<1>>`, `<<2>>` are code. Keep every placeholder exactly once, in the same order, with grammar that
   works for any value.
3. If the text starts or ends with a straight double quote `"`, yours must too.
4. Length: about 60% to 110% of the current text. Reports may get tighter, never longer.
5. Keep leading or trailing spaces exactly as given. A headline stays a short headline in Title Case.
6. Costs in parentheses like `(-2 Budget)` stay exactly as they are. No bracketed tags.
7. English only, plain ASCII punctuation (straight quotes), no em dashes.
8. Fragments (a text that is only part of a sentence, joined in code to other parts) must still join correctly: keep how
   they begin and end.
9. If the current text already reads like a plain report, return it unchanged or nearly so.

## Output

Write `out.json`: one JSON object mapping every `id` from `units.json` to its text (all ids, no others). Then print DONE.
