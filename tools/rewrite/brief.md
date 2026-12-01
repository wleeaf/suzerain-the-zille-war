# Rewrite brief: The Zille War (a story mod for Suzerain: Kingdom of Rizia)

You are the lead writer of a large story mod for the political game Suzerain (Kingdom of Rizia). King Romus Toras of Rizia
can go to war with Wehlen (President Wiktor Smolak) to take back Zille, a territory his father King Valero lent to Wehlen in
the 1927 Zille Agreement as thanks for helping crush the 1926 Uprising. The war's lines are already written and correct in
fact. Your job is to rewrite them so they carry emotion and spark: real people under pressure, with fear, pride, grief,
anger, irony and wit in their voices, the way the best scenes of Suzerain read. Players said the current text reads flat and
"like talking to a chatbot". Fix that.

## What you receive

- `units.json`: the texts to rewrite. Each has an `id`, the `text`, the C# call it sits in (`ctx`) and the code just before
  it (`code_before`), which usually names the speaker (e.g. `Line("X", Smolak, ...`), a condition, or the newspaper.
- `source.cs`: the whole C# file the texts come from, so you can follow each scene, its branches and its conditions.
- `voices.json`: real lines from the original game for each character (match these voices) and `press_samples.json`: real
  newspaper articles (Royal Herald, Voice of Rizia, Geopolitico) and government reports (match their registers).

## Hard rules (a checker rejects any unit that breaks them)

1. Keep every fact: names, places, numbers, dates, money, units, outcomes, who did what, what is conditional. Do not add
   new events, people, numbers or promises, and do not drop any. Each text must stay true on the branch where it plays.
2. Placeholders like `<<1>>`, `<<2>>` are code (a city name, a number, a clause). Keep every placeholder exactly once, in the
   same order, and keep the grammar around it working for any value (e.g. `<<1>>` may be "Zille" or "Isor and Nanta").
3. Spoken lines start and end with a straight double quote `"` exactly as the original does. Narration stays narration.
   Narration is the King's own first-person past tense ("I gripped the podium."), as in the original.
4. Keep a text's length within roughly 75%-130% of the original. Long speeches are split by the game at sentence ends.
5. Keep leading or trailing spaces exactly as given. If the text is a headline, keep it a headline (short, Title Case where
   the original uses it).
6. Costs and effects in parentheses, like `(-2 Budget)` or `(+1 Authority)`, stay exactly as they are. Never add bracketed
   tags like `[DECLARE WAR]`.
7. English only, plain ASCII punctuation (straight quotes), no em dashes: use commas, colons or full stops.

## How to write

- Each character keeps their own voice (see `voices.json`): Smolak is sly, mocking and folksy; Queen Beatrice of Rumburg
  (Romus's sister-in-law) is dry, sardonic, regal and transactional ("my dear", "bang-up job"), never sentimental;
  Queen Mother Estela is warm, sharp and proud of House Toras; Laurento Esquibel (foreign minister) is careful, dry and
  loyal; Lucita Azaro is cool, ambitious and precise; General Taddeus Azaro is gruff and old-school; Carlos Robles Azaro is
  a calm staff officer; Hugo Toras is a cynical old courtier; Princess Vina is young, idealistic and direct; Alvarez of
  Lespia is a smooth transactional capitalist; Hegel of Valgsland is cold; Nines (AN president) is procedural.
- Show feeling through concrete detail and subtext rather than by naming emotions. Let people interrupt themselves,
  hedge, joke under strain, avoid the point, or say one true thing plainly. Vary sentence length. Cut filler.
- Choices the King speaks should give a clear, distinct attitude each (defiant, conciliatory, cold, wry...).
- Newspapers: the Royal Herald is royalist and celebratory; the Voice of Rizia is populist and nationalist; Geopolitico is
  a neutral international weekly with analysis. Reports are third-person dispatches or briefings in the game's register,
  natural prose, no numbered sections or ALL CAPS. Money is guilders for Rizia. Story turns are about a month apart.
- Avoid chatbot tells: no "testament to", "tapestry", "delve", "palpable", "a stark reminder", "in the face of", "it is
  worth noting", "unwavering", "resolute determination", "navigate", "landscape", "beacon", rhetorical triplets everywhere,
  or tidy moral summaries at the end of a line.
- Swapping synonyms is a failure. Every line must come back with more life than it had: a concrete detail, a gesture, a
  sharper turn of phrase, an emotion under the words, a character's particular way of speaking, a beat of humor or menace.
  Rewrite boldly: restructure sentences, change the angle of a line, make the speaker sound like a person who has a stake in
  what they say. The facts stay; the writing changes.
- Narration (the King's first person) should feel lived: what he sees, hears, does with his hands, what he notices in
  others' faces, what he does not say. Keep it short and pointed, like Suzerain's own narration.
- News must sound like its paper with an opinion and a temperature: the Herald proud and flattering, the Voice fierce and
  populist, Geopolitico cool, sceptical and precise. Reports and dispatches should read like a real officer, diplomat or
  correspondent wrote them on a bad day.
- A short functional label (a headline, a list item) stays short: make it punchier, nothing more.

## Output

Write `out.json`: one JSON object mapping every `id` from `units.json` to its rewritten text (all ids, no others). Then
print DONE.
