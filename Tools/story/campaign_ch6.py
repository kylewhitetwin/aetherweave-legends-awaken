"""The new campaign, Chapter 6: Chalchapan (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter VI script", https://claude.ai/artifact/RW3h1qAAM7BZ4LnU6sicai).

Adds Chapter 6's 18 stages (after Chapter 5, before the hidden trial stage), their scenes, their map places, the
Chain-Keeper and the Aurelian boss. Run after campaign_ch5.py:

    python3 -I Tools/story/campaign_ch6.py

Script lines as in campaign_ch1.py. Running it again replaces Chapter 6 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

M, C, T, W, SD = "mossling", "cinderbat", "thornboar", "direwolf", "stormdrake"
RJ, TB = "reefjaw", "tidebreaker"
IB, IR, IG, HD, IC = "ironshod_boar", "ironshod_ram", "ironshod_badger", "warhound_tracker", "ironshod_captain"
DU = "boss_durgan_free"
CK, AU = "chain_keeper", "boss_aurelian_bound"

ENEMIES = [
    {"id": CK, "name": "The Chain-Keeper", "element": "ember", "hpMul": 2.4, "atkMul": 1.6, "defMul": 1.35, "speed": 110, "boss": False, "tier": 9,
     "trait": "Sunder", "traitChance": 0.4, "traitPower": 0.3,
     "desc": "A scarred war-hound in steel who holds the stone that binds the lion prince, wrapped round his fist on a cord.",
     "art": "warhound_tracker", "tint": [0.55, 0.52, 0.58]},
    {"id": AU, "name": "Aurelian, Tidebound", "element": "tide", "hpMul": 7.8, "atkMul": 1.95, "defMul": 1.35, "speed": 118, "boss": True, "tier": 12,
     "hero": "aurelian", "trait": "Harden", "traitChance": 0.45, "traitPower": 0.2,
     "desc": "A drowned prince guarding a harbour that isn't his. He bows before he strikes, and apologises after."},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])

stage("6-1", "The Steel Trail", 41, 1.0, [], "home",
      ("The Steel Trail", "council", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Morning, the council chamber. Three shards hum on Itzel's cushion. Xico has drawn a harbour on the floor in red paint: a chain across its mouth, and a boar on the palace steps.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Chalchapan. Three days east, on the coast. It has sent us salt, fish and shell since my grandfather's day.", "choices": [], "name": "Huemac", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And now its harbour brings steel to our enemies. Send soldiers.", "choices": [], "name": "Yaotl", "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Send me first. If soldiers go in, the people in the middle get hurt.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "There is something else. Three shards can hear better than one. Last night they hummed, and something answered from the coast. If old Lord Atlaco has a piece of the Sunstone, he would never hand it to a boar. And if he hid it, he hid it where only the sea could find it.", "choices": [], "name": "Itzel", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "So we stop the steel, we help Atlaco, and we find the shard before Durgan does.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I'll get my pack.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Not you, Tlachi. Every guard in this city learned to fight obsidian. You've fought steel. Teach them.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi looks at Tezca. Then he nods, slowly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...That's twice.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I'm going. Those blades nearly bought my city. I want to see the hand that sells them.", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I'm going because the boar is there.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "And an envoy needs a herald! I've been practising on the doves.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "And somebody has to patch you all up. Again.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Let's get that harbour back.", "reply": "Together, then."}, {"text": "Ready when you are.", "reply": "Then we leave now."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "As they go, Yaotl calls after them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Bring back the harbour, prince. And its tribute.", "choices": [], "name": "Yaotl", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca stops in the doorway. He thinks of a painting under a white wall. He doesn't answer.", "choices": []}),
      ]))

stage("6-2", "The Fish Sheds", 42, 1.15, [[IB, IR], [IB, IR, IG]], "",
      ("The Fish Sheds", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Three days later, after sand, salt flats and a great many crabs. From the top of the dunes they see Chalchapan: a wide blue bay full of fishing boats going nowhere. An iron chain is stretched across the harbour mouth. Soldiers in steel walk the beach.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "There. The same blades my old lord bought.", "choices": [], "emotion": "angry", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "How do we get past that many?", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The wind turns. Mazātl sniffs. So does everybody else.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Is that... grilled fish?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "\"If you need a good nose down there, follow the smell of grilled fish.\" Come on!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Below the dunes stands a row of drying sheds. In the last one, somebody is arguing with nobody.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "...One fish. A whole bay full of them, and they let me take one a day. ...Who's there? I smell lake water. I smell... a prince.", "choices": [], "emotion": "angry", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Pizo!", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Prince! And the one who smells like nowhere! I came for the fishing. Then the boar came, then the chain came, and now nobody gets in or out.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "You look thin.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "I look hungry. It's different.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Steel boots on the boards outside. The patrol has smelled the fish too.", "choices": []}),
      ]),
      ("The Fish Sheds", "fishers_dock", [
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Five of them, down! Can you do that every day? Because there are a lot more.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We need to get into the palace, to Lord Atlaco.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Through the front? No. But I know an otter who goes in every night. You won't like him. Everybody likes him. That's the trouble.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "pizo", "text": "", "choices": [{"text": "Come with us.", "reply": "Into the city? Past the chain? ...Good. I was getting bored of this shed."}, {"text": "We need a guide.", "reply": "You need a nose. Lucky you."}]}),
      ]))

stage("6-3", "Kanek", 43, 1.0, [], "",
      ("Kanek", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dusk. A hidden cove past the last fish shed. A long, low boat sits in the shallows, heaped with nets. On top of the nets, ankles crossed, lies an otter with a grin, marking a tally book.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Pizo Tollin. Still nose-first into trouble.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Kanek. Still lying on other people's nets.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "My nets. Mostly. And your friends? Let me guess. A prince, a herald, a very angry ocelot, the champion of the Pit, a healer, and...", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at the Weaver for a long time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...something I've never seen before. I'll mark that down.", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You know who I am?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I know everyone in every harbour. It's how I eat. Kanek Ha'. I move things people would rather didn't move.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "A smuggler.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "A merchant with flexible hours.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Torches, coming round the rocks. Steel boots on sand. Kanek doesn't even sit up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Under the nets. All of you. Alligator first.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "xico", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "pizo", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Seven people vanish under the nets. A soldier holds up his torch.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "What's in the boat, otter?", "choices": [], "name": "Soldier", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Tonight? A prince, a herald, and a big green alligator.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Silence. Then the soldier roars with laughter. Kanek tosses him a jar, and the torches go away down the beach.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "You told him!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Always tell the truth, little herald. Nobody ever checks it.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We need to reach Lord Atlaco, in the palace. Can you get us in?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Everyone wants the old turtle, because everyone wants what he hid. Yes. Under the nets, through the water gate. You've just seen how.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What do you want for it?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Not gold. Gold is heavy. A favour, owed to me by the prince of Tonatitlan. I'll name it later.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "That sounds dangerous.", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "It's the safest kind. I always pay my debts, and I always collect them.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Choice", "speaker": "marrek", "text": "", "choices": [{"text": "Tezca, don't.", "reply": "He will, though. Look at his face."}, {"text": "Take the deal.", "reply": "Sensible. I like you already."}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...Deal. One favour.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A whistle from the rocks. Three small children, thin as reeds. Kanek reaches under the nets without looking, pulls out a bundle of dried fish, and throws it to them. They're gone before it lands.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He doesn't mark it in the book.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "You didn't write that one down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Write what down?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Kanek. Everyone says no ship can cross this reef without a Chalchapan pilot. So how did the boar's ships get in?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The grin stays where it is. But the charcoal stops moving. He looks at the empty rocks, where the children were.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...Lucky sailors. Now. Under the nets. Mind the hooks.", "choices": []}),
      ]))

stage("6-4", "The Water Gate", 44, 1.15, [[IB, RJ], [IB, IG, TB]], "",
      ("The Water Gate", "herald_passage", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night. Kanek's boat slides across the bay, and the guards wave. Under the nets, nobody breathes. The palace's water gate is a low arch over black water. Beyond it the storerooms are half drowned: jars floating, steps going up into the dark.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "From here you swim. Ten strokes, then steps. I'll wait here and look innocent.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Pizo stops at the edge.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "...I'll go round.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "There's no round.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Pizo. Can you swim?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "I've never needed to. I don't go deeper than my knees. Nobody needs to go deeper than their knees.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl sits down on the edge beside him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Then don't swim. Hold on to Bram's tail. He's the best swimmer here, and he's too proud to let you sink.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "That's true. Both parts.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Ten strokes. I'll count them with you.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Pizo grabs Bram's tail like a rope. Mazātl counts. On \"eight\", something moves in the dark water ahead.", "choices": []}),
      ]),
      ("The Water Gate", "herald_passage", [
          ("L", {"kind": "Say", "speaker": "pizo", "text": "...Ten. That was ten.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "That was ten.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "I'm never doing that again.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kanek's voice floats in from the boat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "You're doing it again on the way out!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Stage", "speaker": "marrek", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Up the steps, the storeroom is stacked to the ceiling with crates. Bram breaks one open. Steel. An iron boot is burned into every lid.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I know that mark. It was under the feast hall in Xico's city.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "There must be blades for ten cities here.", "choices": [], "emotion": "angry", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I think there are. He sells to all of us. Then we fight each other, and there's nobody left to fight him.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
      ]))

stage("6-5", "Atlaco", 45, 1.0, [], "",
      ("Atlaco", "cold_hall", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The throne room of Chalchapan: shell-white walls, and a floor of blue tile like water. On a great seat carved like a breaking wave sits an old sea turtle, very still. Two steel guards stand outside his door, facing the wrong way. The crew slips in behind the throne.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old turtle doesn't turn his head.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "More of the boar's men? I've told you. I don't know where it is. I'm very old, and very forgetful.", "choices": [], "name": "Atlaco", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're not his. I'm Tezca, son of Huemac.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Now Atlaco turns, slowly. His eyes are not forgetful at all.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Huemac's boy. Come to make sure your father's salt still arrives?", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I've come to help.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "With sixty years of my salt in your belly.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...Then tell me how it works. Please. I've eaten from those baskets all my life, and I never asked.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old turtle looks at him properly for the first time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Every eighty days a collector comes with a painted list. So many jars of salt. So many baskets of fish. If the sea was kind, we fill them. If the sea was cruel, the list doesn't change. Then we fill them with what our children would have eaten.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And if you can't?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then your father sends soldiers instead of a collector. He has never needed to. We can count.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody speaks. Tezca looks at the floor.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "When I'm chief, I'll make it fair.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Atlaco laughs, a dry sound like sand.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Every cub dreams of fair. Your grandfather stood on that same blue tile and said those same words. He meant them, too. Then came a hungry year in Tonatitlan, and the list got longer.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm not my grandfather.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "No. You are your grandfather before the hungry year. Fair is easy to dream, boy. It is never that way in practice.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "So is he wrong to try?", "reply": "No. Only wrong to think that meaning it is enough."}, {"text": "Then what should he do?", "reply": "Stop asking me to trust his heart. I can't eat it."}], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then what would be enough?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Ask who pays. Every time, before you say yes to anything. Then go and look at their faces. Most chiefs stop looking. It's easier.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca thinks about it for a long moment. When he speaks again, he sounds older.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then I won't promise you fair. I'll promise you I'll come and look. Every time the list is painted, hungry year or not. And you can tell me to my face when I'm wrong.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A long silence.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Sixty years, and nobody has offered me that. An honest prince. The sea must be boiling. Come closer.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The night the ships came, I swam the stone out myself, the way I swam as a boy. There is a cave in the outer reef, under the black rocks. You can only see its mouth at the lowest tide, past a deep channel.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "How deep?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Deep.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "...Of course it is.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tonight's tide is the lowest of the moon. You have until an hour before dawn. Go, before the boar's champion finds you.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "His champion?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Mine. The night the ships came, I asked the stone for somebody to guard my harbour. It sent me a boy. The boar's hound caught hold of his chain before I'd even learned his name. So I hid the stone, where nobody could ask it for another.", "choices": [], "name": "Atlaco", "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "But it was your stone. Why doesn't he listen to you?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The stone calls him. The chain pulls him. I had one, and the hound got hold of the other.", "choices": [], "name": "Atlaco", "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Footsteps in the corridor. Not steel boots this time. Lighter ones, tapping on the stone. Unhurried.", "choices": []}),
      ]))

stage("6-6", "Aurelian in the Corridor", 46, 1.2, [[IB, IR], [IB, IR, IG]], "",
      ("Aurelian in the Corridor", "herald_passage", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The crew runs for the storerooms. Steel guards are coming up the corridor, fast, between them and the water gate.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Through them!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
      ]),
      ("Aurelian in the Corridor", "herald_passage", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The corridor goes quiet. Then the torches go out along the wall, one by one. Tap. Tap. Tap.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A young lion walks out of the dark. He wears a long blue coat stitched all over with gold, white fur at his throat, and a small gold crown. His sword is as thin as a reed. His eyes are empty.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody says anything for a moment.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "That's a lion. I thought Garrick was the only one.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "What is he wearing? Is something asleep on his neck?", "choices": [], "emotion": "confused", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "There isn't one knot in it. What's holding it shut?", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "He smells like flowers.", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "He looks like a flower. He looks like somebody turned a flower into a person.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Somebody snorts. Then they're all laughing, the way you do when you've been frightened all night.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Look at that sword! I've picked my teeth with thicker!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "That's their champion? How dangerous can he be? Stay back, I'll do it. Somebody hold his crown.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca isn't laughing. A chain of light runs from the lion's chest to a scarred war-hound in steel, who has the other end of it wrapped round his fist.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Xico. Wait. He's in chains.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Champion. Nobody leaves.", "choices": [], "name": "Chain-Keeper", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The lion bows, beautifully, the way a prince bows. Xico, grinning, bows back.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "xico", "text": "", "emotion": "surprised", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "bram", "text": "", "emotion": "surprised", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody sees him move. Xico is looking at his own empty hands, and his spear is at the far end of the corridor. Bram swings, and hits the wall. Tezca's blow cuts nothing but air. The slim sword stops a finger's width from Mazātl's throat, and shakes there.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody is laughing now.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "Forgive me. I am not permitted to lose. ...Run.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "...Not a flower.", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We can't beat him here. Back to the water gate!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Run!", "reply": "Running!"}, {"text": "Bram, grab Pizo!", "reply": "Got him!"}]}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "fishers_dock_night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Down the stairs, into the black water, ten strokes with Pizo shrieking on Bram's tail, and into Kanek's boat, which is already moving.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I said on the way out! Everyone down!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the steps of the water gate, the lion stands and watches them go. Behind him the war-hound is shouting for boats.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They know where we're going. We have to reach the reef first.", "choices": [], "emotion": "serious"}),
      ]))

stage("6-7", "The Reef at Low Tide", 46, 1.2, [[RJ, TB], [RJ, TB, RJ]], "",
      ("The Reef at Low Tide", "lake_gate", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "An hour before dawn. The sea has drained off the outer reef, and left black rocks, pools, and coral as sharp as knives. Somewhere under the rocks is Atlaco's cave. Behind them, across the bay, torches: Durgan's boats, coming.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Mind your feet. The reef bites.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "It's not the reef. It's what lives in it.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Things are crawling out of the rock pools.", "choices": []}),
      ]),
      ("The Reef at Low Tide", "lake_gate", [
          ("L", {"kind": "Say", "speaker": "marrek", "text": "There. Under the black rocks. ...And there's the channel.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Between them and the cave runs a strip of deep, dark water, fast with the turning tide.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I'll carry him across, like before.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "You won't fit in that cave, big lad. It took a turtle to get in there. It needs somebody small, with a good nose.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everyone tries very hard not to look at Pizo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "...No. Ten strokes. Twice. I'm not doing a river.", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kanek uncoils a rope from his shoulder.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "You don't swim it. I hold this end. The other goes round your middle. You walk along the bottom, and if you let go, I pull you back.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "And if you let go?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I never let go of anything valuable.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Pizo looks at him for a moment, to see if that was a joke. It wasn't.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at the channel. He sniffs, and his ears go up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "...It's in there. I can smell it. Like a hot stone after rain.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "I'll count for you.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "It's more than ten.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Then I'll count more than ten.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Stage", "speaker": "pizo", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Pizo ties the knot himself, twice. He takes the biggest breath of his life, and walks into the sea. Ankles. Knees. He stops. Then he goes deeper.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The rope runs out through Kanek's paws. Mazātl counts out loud. Twenty. Forty. The rope stops moving. Nobody breathes.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then, from under the black rocks, it tugs. Twice.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...That's my nose.", "choices": [], "emotion": "happy"}),
      ]))

stage("6-8", "Aurelian", 47, 1.25, [[CK, IB], [AU]], "",
      ("Aurelian", "lake_gate", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kanek hauls on the rope. Pizo comes up out of the channel half drowned, coughing and grinning, holding something that glows.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Found it! Hot stone after rain! I told you! I...", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stops. The first light is coming, and the water is rising fast. On the black rocks above them stands the lion in the blue coat, dripping, sword drawn. Behind him is the war-hound, with the chain in his fist.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The stone, little thief. Champion, take it.", "choices": [], "name": "Chain-Keeper", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "I am sorry. The tide is coming in, and you will all drown. Please, put down the stone.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "He says please. While he's trying to kill us.", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Nobody call him a flower this time.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "It's not him. It's the chain. And that's the stone that called him, Pizo. If we can get the two of them together...", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Taking things off people is my whole trade.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Choice", "speaker": "marrek", "text": "", "choices": [{"text": "Kanek, get that chain!", "reply": "Already on it."}, {"text": "Everyone, hold the rocks!", "reply": "Hold them. I'll do the rest."}]}),
      ]),
      ("Aurelian", "lake_gate", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the spray, Kanek's paw moves once. The chain isn't in the war-hound's fist any more. Pizo throws the wet stone to the Weaver, who presses it against the thread of light. It breaks with a sound like a small copper bell.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The war-hound looks at his empty fist. Then he looks at Xico, and dives off the rocks. One of Durgan's boats drags him in.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "He's getting away!", "choices": [], "emotion": "angry", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Let him. The chain's broken. Look.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The lion lowers his sword. Colour comes back into his eyes: green, and very tired. He looks at the sea rising round his boots, and he starts to shake.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "The water. The last thing I remember is the water.", "choices": [], "emotion": "frightened", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl steps up beside him. The lion sees who it is, and flinches.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "You. In the corridor. I almost...", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "But you didn't. You told me to run.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "...My father's ship was going down. I was holding his hand. Then there was a light, and a voice in my chest, and it told me to guard a harbour that was not mine.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "You don't have to guard it any more.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He breathes out, as if he hasn't in a long time. Then he bows, properly this time, first to Mazātl, and then to Tezca.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "Prince. I owe you a kingdom, and I have none to give. But I will remember that I owe it.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Stage", "speaker": "aurelian", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Light rises round him like sea mist. He fades, a little at a time, until only the drops of water where he stood are left.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Did he just bow and vanish? Is that allowed?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "They do that.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The water's at our knees. Kanek, the boat!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Knees!", "choices": [], "emotion": "frightened"}),
      ]))

stage("6-9", "The Rising", 48, 1.2, [[IR, IG], [IR, IC, IG]], "",
      ("The Rising", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn. Kanek's boat runs straight into the harbour, past the boar's ships, toward the drum tower at the end of the long pier.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Durgan's got an army in there. There are eight of us.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "There are thousands of us. They just don't know it yet. Somebody has to tell them.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks up at the drum tower, and swallows.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Herald in training. In training. ...Here I go.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Picture", "label": "cg_13_drum_tower"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He climbs. At the top he beats the great drum once, twice, three times. Then he fills his chest, and his voice rolls out over the water.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "PEOPLE OF CHALCHAPAN! Your lord is alive! His stone is safe! The boar's champion is gone! Pick up your oars and your nets and your fishing spears, and TAKE BACK YOUR HARBOUR!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For a heartbeat, nothing. Then curtains are flung back all along the waterfront: fishers, salt-rakers, grandmothers with gutting knives. Three thin children run along the pier with their arms full of stones.", "choices": []}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...Well. I'll be paid in full. Drop the chain, lads! Drop it, and the fish go free!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
      ]),
      ("The Rising", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Street by street, the steel soldiers fall back. Nets drop on them from the rooftops. Somebody's grandmother has a helmet, and won't give it back.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Did it work? I can't hear anything. My ears are still ringing.", "choices": [], "emotion": "confused", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Tzayul. Look.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks. The whole waterfront is looking back at him, and somebody starts to beat the drum again. Three times.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "One left. He's sitting on the palace steps. And he's mine.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
      ]))

stage("6-10", "Durgan on the Palace Steps", 49, 1.3, [[DU]], "",
      ("Durgan on the Palace Steps", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The palace steps. Durgan sits at the top with a roast fish in one hand and his great sword across his knees, laughing at the crowd.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "The lizard! And the prince who doesn't stay down! You took my champion. That was rude.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "He's mine. I've waited since the feast.", "choices": [], "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram steps in front of him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "No. You and me, boar. Round two. No weapons.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Durgan drops the sword with a clang, delighted.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "HA! No weapons! Finally, somebody civilised!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "...I hate you both.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Choice", "speaker": "bram", "text": "", "choices": [{"text": "Go get him, Bram!", "reply": "Watch this."}, {"text": "We're right behind you.", "reply": "Stay there. Watch this."}]}),
      ]),
      ("Durgan", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "They go down the steps locked together, bellowing, and land in the fountain at the bottom. Durgan comes up laughing. Bram comes up laughing. Then Durgan staggers, and for the first time, he gives ground.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "HA! Good! Good! Again!", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A horn sounds from the harbour. On the deck of the largest ship stands a slim grey figure. Her voice comes across the water, flat and cold, and every steel soldier in the square goes still. They know whose words they are.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Durgan. Enough. Come back to the ship.", "choices": [], "name": "Neli", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Durgan's grin fades.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "...My lord calls.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "You don't sound happy about it.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "I like the fighting, crocodile. I like the dinners. The other part...", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at the thin children on the harbour wall, and picks up his sword.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "I owe you a mead, crocodile. I'll pay it on the next battlefield.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Alligator!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Stage", "speaker": "durgan", "text": "", "exit": "walk", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "bram", "text": "", "emotion": "serious", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The ship begins to turn. Tezca runs to the edge of the harbour wall.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "NELI! I know where you came from! You were born one of us!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the rail, the grey figure goes very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You can come HOME! Ix Kanul kept your brushes!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "emotion": "sad", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For one beat, she puts her hand on the rail as if the deck had moved. Then she turns away. The ship sails out past the sunken chain. She doesn't look back. But she has stopped giving orders.", "choices": []}),
      ]))

stage("6-11", "Chalchapan Free", 49, 1.0, [], "",
      ("Chalchapan Free", "council_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "That evening, the throne room is full of fishers, salt-rakers and smugglers, all very loud. Atlaco lifts one flipper, and the room goes quiet. Pizo steps up and puts the glowing shard in it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Sixty years we paid you in salt. Now I give you this for nothing.", "choices": [], "name": "Atlaco", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He holds it out. He doesn't let go.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...No. Not for nothing. I want an end to the tribute.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I can't give you that. It's my father's to give. But I'll ask him, in front of his whole council. And I won't talk about salt. I'll tell him about three children on the rocks who ran for a dried fish.", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old turtle looks at him for a long time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You looked.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You told me to.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Atlaco lets go of the stone.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "He'll keep his word.", "reply": "I believe he will. That's new."}, {"text": "I'll remind him.", "reply": "Good. Every chief needs somebody who will."}], "name": "Atlaco"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the corner, Kanek is marking his tally book.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "One favour, still owed. I haven't forgotten, prince. ...Now. Who wants the best boat on the coast? Because I find, suddenly, that I'd like to see where you go next.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "He wants to come.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I'm offering a service.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "He wants to come. He just makes you pay for it, so nobody notices.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kanek glances down at the older pages of his book. He shuts it quickly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...Fine. I want to come.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I'm going home. Somebody has to tell the Pit about the fountain.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "You got the boar. Again. I got a corridor.", "choices": [], "emotion": "angry", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Stay tonight, all of you. In the morning, I'll tell you a story my grandmother told me. It's about a city that sank into the jungle, and what it took down with it.", "choices": [], "name": "Atlaco", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "fishers_dock_night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Late that night. The whole town is still singing. Tezca is sitting on the harbour wall by himself, and the Weaver sits down next to him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He was holding his father's hand. Aurelian. The ship was going down, and then he was here.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He picks at a bit of dried salt on the stone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "When the chain breaks, they just go. The white warrior. Vesper. Now him. And you came out of the Sunstone, too.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "So if you got hurt. Really badly. If you... Would you go home? Or would you just be gone?", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "I don't know.", "reply": "...Me neither. I was hoping you did."}, {"text": "Maybe I'd wake up at home.", "reply": "Maybe. That would be the good one."}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we're never finding out. You stay behind me. Or behind Bram. He's wider.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's nearly a joke. He isn't laughing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I wouldn't know, you see. Which one it was. I'd only see you fade.", "choices": [], "emotion": "sad"}),
      ]))

def main():
    raw = open(CONTENT, encoding="utf-8").read()
    d = json.loads(raw)
    ids = {s[0] for s in STAGES}
    gone = set()
    for s in d["stages"]:
        if s["id"] in ids:
            for k in ("intro", "outro"):
                if s.get(k): gone.add(s[k])
    stages = [s for s in d["stages"] if s["id"] not in ids]
    at = next((i for i, s in enumerate(stages) if s["id"] == "trial"), len(stages))
    new_stages, new_scenes = [], []
    for sid, name, level, power, waves, place, intro, outro, boss in STAGES:
        st = {"id": sid, "name": name, "chapter": 5, "level": level, "boss": boss,
              "intro": "", "outro": "", "power": power, "place": place,
              "waves": [{"enemies": w} for w in waves]}
        if intro: st["intro"] = "stage_" + sid; new_scenes.append(scene("stage_" + sid, *intro))
        if outro: st["outro"] = "stage_" + sid + "_after"; new_scenes.append(scene("stage_" + sid + "_after", *outro))
        new_stages.append(loans.apply(st))
    d["stages"] = stages[:at] + new_stages + stages[at:]
    d["stories"] = [s for s in d["stories"] if s["id"] not in gone] + new_scenes
    eids = {e["id"] for e in ENEMIES}
    d["enemies"] = [e for e in d["enemies"] if e["id"] not in eids] + ENEMIES
    with open(CONTENT, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("chapter 6 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
