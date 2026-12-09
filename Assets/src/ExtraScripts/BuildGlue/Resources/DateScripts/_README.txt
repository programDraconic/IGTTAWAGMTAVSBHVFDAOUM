DATE SCRIPTS - one text file per date. Edit them in any editor; no Unity changes needed.

Which file is used when: files are sorted by name (date1..., date2...). The first date of a run uses
the first file, the second date the second, and so on. If there are more dates than files, the last
normal file repeats. The file with "final: true" is used for the step whose failure behaviour is
EndRun (the mother-in-law date) and is the only one that can end the run.

HEADER (above the first "-" line)
  name:      who you are talking to
  portrait:  image name: looked up in Resources/Portraits (Wyatt's) then Resources/DatePortraits (chef.png)
  hint:      shown at the top of the screen, to help the player through the date
  reward:    summon id given when you pass (orbiting, hunting, totem, revenge), or blank for none
  final:     true on the last (mother-in-law) date
  start:     happiness at the beginning (higher = easier)
  max:       reaching this passes the date at once
  pass:      happiness needed when the conversation runs out
  ok / good / bad:   default happiness change for those kinds of answers (bad is entered positive)
  intro:     the opening line.   passtext / failtext: the closing line.   Use \n for a line break.

ANSWERS (the tree). Indent two spaces per level. One answer per line:
  - what the player says => what the suitor replies | tag
  tag: ok (default, +small, the chat goes on), good (+bigger, ends this branch), bad (loss, ends this branch)
  Override a value with a number:  | good 5     | bad 4     | ok 2
  A branch also ends when an ok answer has no indented answers under it.
  Put 3 answers at the top level and 2 under each one for the intended shape.
  A top-level branch is used up once taken, whether it went well or badly.
  Lines starting with # are comments. Do not use the characters "=>" or " | " inside the text.
