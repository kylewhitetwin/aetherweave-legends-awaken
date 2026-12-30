using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// What every hero writes on a birthday (Kyle, 29 Dec): a letter for the player's and one for his own, each with a line he says
    /// beside it. Keyed by hero card, so his later forms share them. The name at the foot is added by <see cref="Birthdays"/>.
    /// Month and day are his birthday, as in HeroProfiles (a feast without a date there has one here); 0 is worked out by year.
    /// </summary>
    public static class BirthdayLetters
    {
        public class Of { public string hero, yours, yoursSay, his, hisSay; public int month, day; }

        public static readonly List<Of> All = new List<Of>();
        static readonly Dictionary<string, Of> byHero = new Dictionary<string, Of>();

        public static Of Get(string card) { Of o; return card != null && byHero.TryGetValue(card, out o) ? o : null; }

        static void Add(string hero, int month, int day, string yours, string yoursSay, string his, string hisSay)
        {
            var o = new Of { hero = hero, month = month, day = day, yours = yours, yoursSay = yoursSay, his = his, hisSay = hisSay };
            All.Add(o); byHero[hero] = o;
        }

        // for each: the letter on the player's birthday, what he says beside it, the letter on his own, what he says that day
        static BirthdayLetters()
        {
            Add("vesper", 10, 13,
                "Weaver,\n\nI don't usually do birthdays. But I walked over your roof last night and fixed the loose thatch. It's been dripping on your mat. You never said.\n\nLook up later. I'll be the part of the dark that isn't moving.",
                "Happy birthday. Don't look round. ...I just wanted to say it.",
                "Weaver,\n\nNobody knows my birthday. I don't either. So I've decided it's tonight, the night I came back.\n\nThere's a second cup on the roof. I poured it myself. That's all I'm saying.",
                "It's my birthday. I decided. You're allowed to know.");
            Add("tezca", 6, 1,
                "WEAVER!\n\nIt's your birthday, and I got up before the sun so I'd be first. Was I first? If Ollin's letter got there first, he cheated.\n\nRace you to the top of the temple steps. You can have a head start. A small one.",
                "Happy birthday! Race you! Three, two... I've already started!",
                "Weaver!\n\nIt's my birthday AND the dawn feast, so there are twice as many tamales. I counted.\n\nI have to stand still for the whole speech. Come stand next to me, and don't make me laugh. Save me your honey tamale? ...Fine. Half.",
                "It's my birthday! Race you to the tamales!");
            Add("ollin", 3, 2,
                "Happy birthday, Weaver.\n\nThere are warm tortillas by your door, a jar of water, and two blankets in case it turns cold. I asked everyone to let you sleep in. Tezca lasted until sunrise. I'm sorry.\n\nYou look after all of us. Today, sit down. I'll do the counting.",
                "Happy birthday. Have you eaten? Eat something. Then happy birthday again.",
                "Weaver,\n\nIt's my birthday. You don't need to do anything. I've already swept.\n\nMother is making squash-blossom soup, and she's made too much on purpose. Please come. I counted the bowls, and yours makes the number right.",
                "It's my birthday. I'm fine. Have you had water?");
            Add("garrick", 1, 3,
                "Weaver,\n\nMapach let slip what day it is, so I kept the forge lit for you all night.\n\nI made you something small. Nobody ordered it. That makes it the best kind of work there is. Come by after dark. The fire's warm.",
                "Go on, then. Open it. I'm not nervous. You're nervous.",
                "Weaver,\n\nIt's my birthday, so I let the forge go cold. First time in twelve years. It's very quiet. I don't care for it.\n\nCome keep me company until I give in and light it. You bring the turkey. I'll bring the stories.",
                "It's my birthday. The forge is cold. I keep looking at it.");
            Add("jasper", 3, 4,
                "Special delivery!\n\nOne letter for you, from me. I wrote it, I carried it, and yes, I read it. I've got everyone else's here too. The knots are just how I found them. Mostly.\n\nDon't open mine last. Couriers always get opened last.",
                "I carried every one of these. Mine's the good one.",
                "Weaver,\n\nNobody knows my real birthday, so I use today: my first delivery ever. One basket of chillies, two streets over. I got lost twice.\n\nI carry messages to the whole city, and hardly any have my name on them. Just saying. No reason. I'll be at the post all day.",
                "It's my birthday. Officially. I've a painted message to prove it. I painted it.");
            Add("hildergrant", 11, 9,
                "Weaver,\n\nI bet the whole dice table I could guess your birthday. I won, naturally. I'd asked Mapach first.\n\nYour share of the winnings is one fine supper, my treat. I don't say that often. Ask anyone I owe.",
                "Cut the deck. Birthday luck's real. I've priced it.",
                "Weaver,\n\nIt's my birthday, and for once nobody at the table wants anything from me. It's unnerving.\n\nCome and play a hand. No stakes. I've never played for nothing before, and I'd like my first time to be against somebody I trust.",
                "My birthday. Go on, pick a card. They're all good today.");
            Add("bartholomew", 10, 30,
                "Weaver,\n\nIn my kingdom, a knight stood watch at your door on your birthday. So if you find me outside yours this morning, that's why.\n\nTochin is guarding the window. He has asked me to say that he's doing it very well.",
                "Many happy returns, Weaver. Your door is quite secure.",
                "Weaver,\n\nToday is my birthday. I had meant to spend it mending armour, and Tochin has hidden the armour.\n\nI'm told I must sit down and be given bread. I'd be glad of your company. I'm not practised at sitting down.",
                "It's my birthday. I'm under orders to enjoy it.");
            Add("elden", 2, 2,
                "My dear Weaver,\n\nI looked up your day in the painted books. Thirty years of study, and they all agree: a good day to be born, and an excellent one for asking questions.\n\nI've saved you the seat by the torch, and cacao. With honey, this once.",
                "Congratulations on completing another year. Full marks.",
                "My dear Weaver,\n\nIt's my birthday. My students asked how old I am, and I told them to work it out from the calendar. They've been at it since dawn. It's wonderfully quiet.\n\nCome up to the house of books. I have cacao, and nobody to correct.",
                "My birthday? So it is. I'd marked the page and lost the book.");
            Add("durgan", 12, 21,
                "WEAVER!\n\nBIRTHDAY! That means a feast! I've roasted everything. If you can't find something today, I've probably roasted it.\n\nBest of nine at arm-wrestling after. I'll let you win one. ONE. Come hungry!",
                "HA! There you are! Sit! Eat! You're a year bigger!",
                "Weaver!\n\nMidwinter's my birthday. Longest night of the year, so it's the longest party of the year. That's just sums.\n\nThere's a place at the table for you. I won't start until you're in it. Don't be long. I'm very hungry.",
                "It's my birthday! What? Louder? IT'S MY BIRTHDAY!");
            Add("caelum", 5, 1,
                "My dear Weaver,\n\nA birthday deserves an orchestra. I could only find a drum, a clay flute and Durgan humming. We've rehearsed. Please act surprised.\n\nSave me a dance? If your feet are tired, we'll simply stand there and look magnificent.",
                "You look splendid. And no, I'm not saying it because it's your birthday.",
                "My dear Weaver,\n\nIt's my birthday. In Vienna I'd have had three hundred guests, and not known one of them.\n\nThis year I've invited four. You're first on the list. Come as you are. I intend to, and it's taken me all morning to be brave about it.",
                "It's my birthday. Be kind to me, or gossip with me. Either will do.");
            Add("aurelian", 7, 7,
                "Dear Weaver,\n\nAt my father's court a birthday had forty courses, and I never once got to finish talking to anybody.\n\nSo I've asked for one pot of fish stew, two stools and no speeches. I'll be by the canal at sunset. Bring only yourself.",
                "No bowing today. Except from me. To you.",
                "Dear Weaver,\n\nIt's my birthday, and I'd like to lose at something. The ballgame, a swimming race, anything. People were always so careful to let me win.\n\nWould you beat me properly? It's the only gift I want. And stew, if there's any going.",
                "It's my birthday. Please don't call me Your Highness. ...Fine. Once.");
            Add("kael", 3, 19,
                "Weaver.\n\nHappy birthday.\n\nI practised that for an hour. There was more. I've forgotten it.\n\nSupper at ten. I'm cooking. Itzi says it's edible. Come.",
                "Felicidades, Weaver. There. I said it out loud.",
                "Weaver.\n\nMy birthday. I told no one. Then I told you.\n\nIn Seville the orange trees would be in flower now. Walk with me by the canals at dawn. I'd like to tell somebody about them. In whole sentences, even.",
                "It's my birthday. I don't need anything. ...You could stay.");
            Add("brannoc", 12, 12,
                "Weaver,\n\nIn my mountains, on your birthday you go down to the lake and tell it one true thing from the year.\n\nYour lake will do. I've left roasted maize and honey on the shore. Eat first. Then tell it. I'll stand far enough away not to hear.",
                "Another year kept, Weaver. That's no small thing.",
                "Weaver,\n\nTonight is the lake rite at home. I was born under it. This year the lake must do without me.\n\nI've lit a fire by your water, and there's food for whoever walks up. I hope it's you. A guardian shouldn't eat alone on his birthday. My mother was firm about that.",
                "Today I'm a year older, and the lake is not. Sit. Eat.");
            Add("rowan", 3, 21,
                "Happy birthday, Weaver!\n\nI asked the garden what you'd like, and the marigolds were very sure about it. There's a pot of them by your door. They've still got their roots, so they can stay.\n\nPlease water them. They'd like to see next year with you.",
                "They opened this morning. Just for you, I think.",
                "Weaver!\n\nIt's my birthday, and it's the first day of spring, so everything else is having one too.\n\nWill you come and plant something with me? You pick the seed. I'll pick a name for it. Then we can visit it every day.",
                "It's my birthday! The seedlings sang. Well. They leaned.");
            Add("marrek", 6, 16,
                "Weaver,\n\nI've got you a pearl. Genuine. Paid for, even. I asked the stallholder to swear to it, because I knew you'd ask.\n\nThere's a boat waiting after dark, too, and a channel nobody's supposed to know. You don't owe me a thing for it. Look at that. I'm growing.",
                "No tally today. My hands don't know what to do.",
                "Weaver,\n\nIt's my birthday. I've told three different stallholders it was last week, so I'm doing very well for free fish.\n\nThis is the true one, though. You're the only one I've told. Come out on the water with me. I'll bring the fish.",
                "Real birthday, this time. Rule one: always smile. Easy today.");
            Add("lucien", 5, 25,
                "My dear Weaver,\n\nI bowed to eleven people on the way to deliver this, and told every one of them it was your birthday. Only the potter's dog walked off.\n\nI would have brought white roses. There are none here, so I've carved you one. This one truly won't wilt.",
                "Your servant today, Weaver. By choice, which is the best way.",
                "My dear Weaver,\n\nToday is my birthday. My mother used to wake me before the sun so we could greet it properly, the two of us, in the garden.\n\nWould you come and see the dawn with me? You needn't dress for it. I'll bow for both of us.",
                "It's my birthday. I've bowed to the sun already. It took it very well.");
            Add("noct", 10, 31,
                "Weaver,\n\nYou've had another birthday. I'm told the thing to say is \"how nice\". How nice.\n\nI've written you a tune. It's in a major key. Nobody else knows that I know any. Come to the temple steps after dark, and don't bring a crowd.",
                "Happy birthday. I practised saying it without sounding sorry for you.",
                "Weaver,\n\nIt's my birthday. When I was small, the bells rang all night for it. They were for the dead, but nobody told me until I was nine.\n\nCome and sit on the steps. I'll play. You needn't clap. I'd notice if you weren't there, that's all.",
                "My birthday. It'll be dark early. A thoughtful gift.");
            Add("ishan", 12, 22,
                "Weaver!\n\nThe sun is standing exactly where it stood when you were born. I worked it out. Well, nearly. Half a degree. I won't bore you.\n\nI'll be on the summit tonight to show you the rest. If I'm not on the summit, please come and find me. I'll be near it. Probably.",
                "Happy birthday! It is today? Good. I've been ready since yesterday.",
                "Weaver,\n\nIt's my birthday, and the longest night of the year. More stars than any other. I've always thought that was generous of somebody.\n\nCome and count some with me. I'll start in the north. You start wherever you like. We'll meet in the middle, if I don't wander off.",
                "It's my birthday! I set out this morning to tell you, and got lost.");
            Add("griff", 8, 5,
                "Heh-heh! Weaver!\n\nYour cacao beans are no good in my tavern today. Everything's on me, all day, and I won't hear a word about it.\n\nThere's a pot of chilmolli on and a stool by the fire. I've got a new joke, too. It's got no ending. You're going to hate it.",
                "There's the birthday face! Sit, sit! Who's hungry?",
                "Weaver!\n\nIt's my birthday. The whole tavern shouts it at me before breakfast now. Heh. I pretend to mind.\n\nCome by and shout it too. Loud as you like. I've saved you the good stool, the one that doesn't wobble.",
                "Birthday! Mine! Everything's on the house. It's my house. Heh-heh!");
            Add("thane", 3, 20,
                "Weaver,\n\nAnother ring. That's how trees count it. A hard year makes a thin one, a good year makes a wide one. You can't tell which until later.\n\nI'd guess this one's wide. Come and sit in the garden. There's no hurry. I'll be there all day.",
                "Another ring on you. It looks well.",
                "Weaver,\n\nFirst day of spring. I'm a year older. So's the moss.\n\nI'd like a slow walk and a quiet sit. If you've an hour, spend it here. If you've only a moment, come anyway. We'll take it slowly.",
                "My birthday. No need to shout. The seedlings are asleep.");
            Add("lumen", 2, 14,
                "Weaver! WEAVER!\n\nI've written you a birthday song! It has only twelve verses, because I was asked to think of other people.\n\nThe chorus is your name. The second chorus is also your name, but higher. I'll be in the courtyard. So will everyone else. I've told everyone.",
                "Ahem. Mi, mi, mi. Are you ready? You're not. Nobody is.",
                "Weaver!\n\nIt's my birthday! At home the whole village sang for you on your day. All of them, all at once, all wrong.\n\nI've sung for everybody in this city, and it's been a long while since anybody sang for me. You don't have to be good. You really don't. Just be loud.",
                "It's my birthday! I'll take requests. And applause. Applause first.");
            Add("pip", 4, 3,
                "GREAT WARRIOR WEAVER!\n\nHappy birthday! I guarded your window all night. I only fell asleep two times. Nobody got in. A beetle got in.\n\nI'm taking you kite flying. That's an order from your shield-bearer. Please. You can hold the string first.",
                "Happy birthday! I saluted! Did you see? I'll do it again!",
                "Weaver!!\n\nIt's my BIRTHDAY. I'm bigger. Lord Tlachi measured me against the gate. One finger! One whole finger!\n\nCan you come to the roof? There are honey rolls, and I'm allowed to stay up until the second conch. I saved you the place next to me.",
                "It's my birthday! Do I look taller? Look again!");
            Add("toma", 0, 0,
                "Dear Weaver,\n\nGrandmother said you should never walk into a new year in the dark. So I've hung lanterns from your door to the causeway. Follow them.\n\nThere's a table at the other end, and too much food on it. Everybody's coming. Nobody eats alone on a birthday.",
                "Happy birthday! Careful on the step. I've put a light there too.",
                "Dear Weaver,\n\nIt's my birthday, and the moon's full. At home we'd all be out on the bridge with cakes, looking up.\n\nTonight that same moon's over my grandmother's street. Come and look at it with me? I made cakes. The maize ones came out best.",
                "It's my birthday, and the moon's round. Grandmother says that's lucky twice.");
            Add("bram", 8, 2,
                "Weaver!\n\nBirthday rules: you don't pay, you don't cook, and you win every arm-wrestle. I've told everybody. Durgan's sulking.\n\nMa sent squash. She's never met a birthday she couldn't feed. There's enough for six, so that's you and half of me.",
                "There's the champ! Arms up! Let 'em hear it!",
                "Weaver!\n\nMy birthday! The Pit's shut, so nobody gets to hit me today. Feels weird. Kinda nice.\n\nCome float in the canal with me. You just lie there with your eyes above the water and do nothing. I'm the best in the city at it.",
                "It's my birthday! Nobody punch me till tomorrow!");
            Add("hector", 4, 12,
                "Weaver,\n\nName: Weaver. Reason: birthday. That's how it would go in the gate book. You may pass all day, and nobody's allowed to ask you anything. I've told both watches.\n\nI practised the birthday glyph eleven times. This is the best one.",
                "Name and reason! ...I know your reason. Happy birthday!",
                "Weaver,\n\nIt's my birthday. I did my drills first, so it's all right to say so.\n\nI've been given the evening off. I don't really know what people do with one. Tochin says kites. Could you come? You'd tell me if I was doing it wrong.",
                "It's my birthday. I'm a year older. Do I sound it?");
            Add("reyn", 9, 27,
                "Weaver,\n\nI tracked this day down. Took a while. You don't leave many signs.\n\nClimb up to the lookout at sundown. There'll be rabbit on the fire. You eat and look at the sky. I'll watch everything else. That's the gift. One night when you don't have to look over your shoulder.",
                "Found you. Happy birthday.",
                "Weaver,\n\nBirthday. Mine. Where I'm from, you go off alone and listen to the wind.\n\nI tried it this morning. It was quieter than I remembered. There's room at my fire, if you don't mind not talking much.",
                "My birthday. Keep it down. ...You can know.");
            Add("finn", 2, 12,
                "HA! Weaver!\n\nHappy birthday! I caught you a fish. It was huge. I got hungry on the way over. So this is a letter about a fish.\n\nCome swim the west canal with me and we'll catch another. Winner gets the head. I'm letting you win. Don't tell anybody I said that.",
                "Happy birthday! Smile! No, bigger! Show the teeth!",
                "Weaver!\n\nIt's my birthday! On the reef you got thrown in the sea for it. It was the good kind of thrown.\n\nSo come to the canal and throw me in. You'll need help. Bring Bram. Bring everybody. There's fried fish after, and I'm even using a tortilla.",
                "My birthday! Throw me in the canal! Go on! Harder than that!");
            Add("ozric", 5, 20,
                "Weaver,\n\nIt's your birthday, so I've made you a brew. No hex in it. I checked. Then I checked again, because you'd ask.\n\nDrink it warm. It tastes of mud for a moment, and then it doesn't. Sit with me while you have it, if you've nothing better to do. The frogs won't mind.",
                "Hmph. You're older. So's everything. Drink up.",
                "Weaver,\n\nSomebody's told you it's my birthday. I'll find out who.\n\nIf you're set on coming, come when the mist's up. Don't bring a crowd. Don't bring a song. If Itzi's burnt any tamales, you may bring those.",
                "Yes, it's my birthday. No, I don't want a fuss. ...What kind of fuss?");
            Add("corin", 11, 8,
                "Dear Weaver,\n\nHappy birthday. A gift should be something a person wouldn't get for themselves. So here is my prescription: one whole day of rest.\n\nBroth's on the hearth. Feet up. If I see you carrying anything heavier than a spoon, I'll be very cross.",
                "Let me look at you. Tired eyes. Good colour. A year wiser, I'd say.",
                "Dear Weaver,\n\nIt's my birthday, and I've shut the clinic. I've opened it twice since, just to check it was shut.\n\nCould you come and cook me something? It doesn't matter what. Nobody ever tells a physician to sit down and eat. I believe you would.",
                "It's my birthday. I'm resting. This is me resting. Is that a cough?");
            Add("kesh", 8, 14,
                "Weaver.\n\nIt's your birthday. Don't get sentimental. I've got a reputation.\n\nI haggled an old man down to nothing for an amaranth cake, then felt bad and paid him double. So that's the most expensive cake in the city, and it's yours. Eat it slowly.",
                "You look pleased. Stop it. It's catching.",
                "Weaver.\n\nIt's my birthday. That's not a hint. If it were a hint, I'd say the night market opens at dusk, and the stall by the well sells something far too sweet.\n\nI'll be there. Back to the wall. There'll be room next to me.",
                "It's my birthday. Be nice to me. Not that nice. People are looking.");
            Add("tavi", 2, 2,
                "Weaver! Happy birthday!\n\nI ran this over myself so I'd be first! I wasn't first. Tezca was already on your step.\n\nSo I've run round the city and told everybody instead. The lower city knows. The well knows. A very surprised turkey knows. There are tamales by the stairs. They're still warm. I ran.",
                "Happy birthday! I said it first! Did I say it first?",
                "Weaver!\n\nIt's my birthday, and nobody's allowed to give me a message to carry. All day! I don't know what to do with my legs.\n\nCome up on the roofs? I'll show you a good one. We can sit. I've heard people do that.",
                "It's my birthday! I've got the day off! I ran here to tell you!");
            Add("renzo", 9, 21,
                "Weaver, my friend,\n\nNobody goes hungry on their birthday. Not on my street.\n\nThere's a basket by your door. Squash, beans, the good tamales from the bottom of the pot. And before you ask, no, you can't pay me. Come and shell beans some slow afternoon, and tell me how the year's been.",
                "Happy birthday! Eat that while it's hot. I'll wait.",
                "Weaver, my friend,\n\nMy birthday falls on the maize harvest, so every year the whole market throws a feast, and I pretend it's for me.\n\nCome early, before the crowds. I'll be at the stall. The first tamale out of the pot goes to you. That's how I like to start a year.",
                "My birthday, and a good harvest with it! Sit! Eat!");
            Add("nilo", 6, 21,
                "Weaver! Don't look at the east wall yet!\n\nI painted you something. All right, now look. It's you, with the sun behind you. I got the sun a bit big. That's how it looked.\n\nHappy birthday. If they whitewash it, I'll do it again tomorrow. I've got plenty of yellow.",
                "Hold still! It's birthday light. You only get it once a year.",
                "Weaver!\n\nIt's my birthday, the longest day there is! I get more sun than anybody. I've never got over it.\n\nMeet me at noon by the big wall. I've saved you a corner and a brush. Paint anything. I won't fix it afterwards. I'll want to. I won't.",
                "It's my birthday, and the sun's staying up late for it!");
            Add("tzayul", 5, 1,
                "HEAR YE, HEAR YE!\n\nToday is the birthday of the WEAVER! I've announced it from the temple steps, the market and your roof. That was me, at dawn. Sorry about the roof.\n\nThere are garlands on your door. I made them. They're only a bit crooked. Happy birthday!",
                "HAPPY BIRTHDAY! ...Too loud? It's a loud sort of day.",
                "Hear ye, Weaver!\n\nIt's MY birthday, and it's the garland feast, so the drums are already out. I like to think they're for me.\n\nWill you stand at the front today? If I look out and see you, I won't forget my words. Probably. I've painted them on my hand.",
                "An announcement! It's my birthday! End of announcement!");
            Add("breno", 12, 1,
                "Weaver!\n\nHappy birthday. I got you something. It's wrapped. Nobody's looking for it. You can't prove anything.\n\n...All right, I bought it. At full price. From a stall, with people watching. I felt sick. That's how much I like you. Don't spread it around.",
                "Heads, it's your birthday. Tails, it's also your birthday. See? Fair.",
                "Weaver,\n\nIt's my birthday! That's true, by the way. I've had nine of them this year, so I see why people ask.\n\nMeet me on the roof over the market at dusk. I'll bring roasted squash seeds. I'll even tell you where I got them.",
                "It's my birthday. No, really. Why does nobody ever... it's REALLY my birthday!");
            Add("lanu", 8, 8,
                "Weaver,\n\nDon't make a fuss about this. There's a flower on your step. It only opens at night, so don't go poking it. The wind left it there.\n\nHappy birthday. That's it. That's the letter. Go away. ...You could come by after dark, if you're quiet.",
                "What? I was just standing here. Near you. On your birthday.",
                "Weaver,\n\nIt's my birthday. I'm only telling you so you don't hear it from someone loud and bring them.\n\nI'll be in my tree. There's ripe fruit. Very ripe. You can have the good branch. Don't sing.",
                "It's my birthday. Stop looking at me. ...You can look a bit.");
            Add("pizo", 7, 14,
                "Weaver!\n\nI smelled it on the wind this morning. Smoke, tamales, somebody humming. Birthday. I'm never wrong.\n\nI caught you eight fish. Six. There's five. Come down to the reed beds at low water, and we'll get the other three back.",
                "Happy birthday! Sniff that! That's YOUR supper!",
                "Weaver,\n\nIt's my birthday, and my tail's been stiff since sunrise. That means something good's coming. It's either a very big fish or you.\n\nMeet me in the shallows. Low water's at noon. Don't be late. I can't wait. I've never been able to wait.",
                "My birthday! What did you bring? I can smell it! Don't tell me!");
            Add("kemmet", 12, 31,
                "Weaver,\n\nI have kept the last hour of a great many years, and I've seldom had a reason to remember an ordinary day. I've made a note of this one.\n\nI set your year against my feather. I won't give you the figure. It was a good year. I'd like to see the next.",
                "Happy birthday. I've checked. It balances.",
                "Weaver,\n\nTonight is the last night of the year, and my birthday, so far as I have one. In the Hall, I kept this hour alone.\n\nI'll be on the palace roof. Come and see the year out with me. Bring dates, if there are any. I have a second cup. I've balanced it on a spoon.",
                "The year ends tonight. So does my excuse for not having a birthday.");
            Add("ari", 3, 22,
                "HA! Little Weaver!\n\nBirthday! On my river, the whole crew lifts you over their heads, canoe and all! Here it's just me, so hold on tight.\n\nThere's a feast by the water, and I've got your favourite. A captain knows these things. Come and eat until you can't paddle!",
                "Up you go! There! Now everybody can see whose birthday it is!",
                "Little Weaver!\n\nIt's my birthday! Back home the river floods today. It always sent me a present. Mostly logs.\n\nCome and sit in my canoe and sing with me. You don't know the words? Nobody does! We'll make them up. The louder, the better!",
                "It's my birthday! Big breakfast! Big supper! And a big one in between!");
            Add("lin", 4, 5,
                "Weaver,\n\nI had one word for you today. I painted it forty times at dawn, until it came out right. It means \"a long road, with company\". It's shorter where I come from.\n\nThe branch above the market is dry, and there's room. Come up when the noise gets to be too much.",
                "A year. You carried it well.",
                "Weaver,\n\nI was born on the day we sweep the graves. As a boy, I thought everyone was sad about me.\n\nI've swept a stone by the lake, for the people who taught me. Afterwards I'll drink hot water and pretend it's tea. You pretend better than I do. Come.",
                "It's my birthday. I told the rain. We'll see if it comes.");
            Add("xico", 2, 2,
                "Weaver,\n\nIn Tlaxcatlan, you fight somebody on your birthday. If you win, it's a good year. If you lose, it's a better one, because you've learned something.\n\nI'll be in the maize fields with two practice spears. I won't go easy on you. That's the respect part. Happy birthday.",
                "You're still standing. Good. Do it for another year.",
                "Weaver,\n\nIt's my birthday. I've beaten four people already, and it isn't noon.\n\nCome and watch me beat the fifth. Then sit down with me and have some atole. I don't ask people to sit down with me. So that's your gift, and it's not even your day.",
                "My birthday. Insult me. Go on. A proper one. It's tradition.");
            Add("cuica", 1, 30,
                "My dear Weaver,\n\nThere's a fire lit in the square tonight. People will tell you it's for the festival. I told them to say that.\n\nIt's for you, and so is the dance. I've never done it in front of anyone. Stand where I can see you. If I fall, clap anyway.",
                "Everyone's staring at you today. Marvellous, isn't it?",
                "My dear Weaver,\n\nIt's my birthday, and the fire lord's feast, so the whole city has turned out in its best. I've decided not to correct anybody about why.\n\nBut come and find me before the drums start. I brush my tail for an hour first. It's dull on my own.",
                "It's my birthday. You may admire me. A little longer. There.");
            Add("kusi", 6, 21,
                "Weaver! Happy birthday!\n\nI tied you a cord. The first knot's your name. The second's \"happy\". The third was going to be \"birthday\", but I was telling somebody about the soup at the seventh way station, and it might say \"potato\".\n\nKeep it anyway. A potato's good luck. Did I tell you about the soup?",
                "Happy birthday! I ran the whole way! It's next door! I went the long way!",
                "Weaver!\n\nIt's my birthday! In my mountains it's the sun festival, with drums on every peak. I used to hear them all along the road.\n\nI'll run up the temple stair at dawn and shout. If you hear me, shout back. That's how we say \"come to breakfast\". It's also how we say \"look out\".",
                "It's my birthday! Which reminds me of a bridge! It's a short story! It isn't!");
        }
    }
}
