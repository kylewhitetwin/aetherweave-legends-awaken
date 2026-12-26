# Story cast art for named people who are not heroes

`<name>_full.png` stands on the story stage; `<name>_<emotion>.png` (neutral, happy, serious, surprised,
angry, sad, embarrassed, confused) is the bust in the text box. `<name>` is the speaker's name in lower case,
spaces as underscores. No update is needed: the game loads them while a scene plays. Without a file the person
speaks from off stage.

In now (owner-approved NPC package, 20 Dec 2026; imported by `Tools/art/npc_cast_import.py`):

| Key | Who | Art |
| --- | --- | --- |
| balam | Balam, Great Chief (future 5-star hero) | full + 8 busts |
| itzel | High Priestess Itzel, snowy egret | full + 8 busts |
| yaotl | War Chief Yaotl, harpy eagle | full + 8 busts |
| ameyal | Elder Ameyal, tapir | full + 8 busts |
| ollin | Ollin, axolotl servant | full + 8 busts |
| aldent | Lord Aldent, the bull (write the speaker as "Aldent") | full + 8 busts |
| neli | Neli, the interpreter, mockingbird. **Pending: the art draws her as female; owner to decide whether she stays female and whether she becomes playable (24 Dec)** | full + 8 busts |
| priest | Temple priest, spoonbill | full + neutral |
| coralgate_lord | Lord of Coralgate, sea turtle: named **Lord Atlaco**, lord of Chalchapan (owner, 24 Dec) | full + all 8 expressions (7 added 24 Dec, aligned to the neutral) |
| cacamatl | Lord Cacamatl of Tetzcatlan, axolotl (wild-type olive, burgundy gill fronds; not Ollin) | full + all 8 expressions (24 Dec) |
| maxixcatl | Lord Maxixcatl of Tlaxcatlan, sloth, wears the Maize Crown | full + all 8 expressions (24 Dec) |
| runner | The prologue's runner: Tavi Fleetfoot before he joins (a mouse since 23 Dec; the rabbit art is retired) | full + 8 busts |
| stallholder | The stage 1-1 stallholder: Renzo Maiz before he joins | full + neutral |

The runner and stallholder are heroes appearing as civilians (owner's decision): keep this art for those
scenes, and don't backport it onto their hero art. Ironshod enemy art waits in `Art/Enemies/` (raider_captain,
raider_boar, raider_ram, raider_badger, warhound_tracker) for the Chapter I enemy entries.
