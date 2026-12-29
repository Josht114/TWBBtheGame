INCLUDE common.ink
// First Well, 1911.

>>> place field
>>> cast oilman stage oilman
>>> cast son stage2 son
>>> cast townsman crowd1 townsman
>>> cast townswoman crowd2 townswoman
>>> cast associate edge associate
>>> play oilman limp
>>> title "First Well"
>>> music work
townswoman: Is it true about the school?
* [Make them see it]
    oilman: It'll have a bell. You'll be sick of the bell. There'll be a road to it that doesn't take your axle off, and wheat, where you're standing now.
    townswoman: Wheat, he says.
    She says it as if trying on a hat.
* [Keep it short]
    oilman: It's true when it's built. Watch me and see.
-
townsman: And bread. My wife says a town with bread is a town.
oilman: Then you'll have bread till you're tired of it.
>>> land wells=3 weeks=5 "Build up the field: three wells, and keep an eye on your promises"

>>> place ranch
>>> cast oilman start oilman
>>> cast son camp son
>>> play oilman limp
>>> music hollow
>>> walk camp "Sit with {son}"
son: {daughter_short} didn't come out today.
oilman: Is she ill?
son: He hits her. When she won't say her prayers.
son: She says it isn't very hard. She said that part twice.
* ["Thank you for telling me."]
    oilman: Thank you for telling me. That's what partners are for.
    >>> kinship 4
* [Say nothing at all]
    He looks at the house until the boy looks at it too.
-
>>> cast rancher porch rancher
>>> cast daughter yard daughter
>>> walk yard "Go to the house"
>>> shot close
rancher: Mr. {oilman_short}. We're about to eat.
* [Speak to the girl, loudly enough for him]
    oilman: {daughter_short}. That's a new dress. There's going to be a good many new things here.
    oilman: And one or two old ones that stop. Isn't that so? There'll be no more hitting.
    daughter: No, sir.
    oilman: No. I'd hear about it. I hear everything on this land. It's mine.
    The old man studies his plate through the open door.
    >>> flag protected_girl_soft
* [Speak to him directly]
    oilman: If you lift your hand to her again, I'll take it for a matter between you and me.
    rancher: She is my daughter.
    oilman: It's my porch.
    >>> flag protected_girl_hard
    >>> contempt 2
-
daughter: Are you going to live here always?
oilman: No. But you'll never know which day I'm coming.
>>> kinship 3

>>> place field
>>> cast preacher shack preacher
>>> cast oilman start oilman
>>> play oilman limp
>>> music off
preacher: The new well opens tomorrow. I'd like to bless it.
oilman: Would you.
preacher: Two minutes. You'll say my name, and I'll walk up from the back, so that they turn round. It goes better when they turn round.
* [Agree]
    oilman: Say your name, and you'll walk up.
    preacher: "{preacher_short}, the son of these hills." Something like that. You'll find the words.
* [Agree, too pleasantly]
    oilman: From the back. That's clever. I'd never have thought of that.
    preacher: I think of it as a kindness to them.
-

>>> place field
>>> cast oilman stage oilman
>>> cast daughter stage2 daughter
>>> cast son crowd4 son
>>> cast preacher crowd2 preacher
>>> cast townsman crowd1 townsman
>>> cast townswoman crowd3 townswoman
>>> play oilman limp
>>> sound crowd "A crowd settles"
>>> shot wide
He can see {preacher_short} at the back, already standing straighter.
* [Leave him there]
    oilman: I'm no speaker, so I'll be done before you've noticed. This is {daughter}. Her family's kept this ground a long time. So this one's named for her.
* [Look straight at him, then leave him there]
    oilman: I was asked to say a name today.
    A breath. The young man at the back takes half a step.
    oilman: {daughter}. Come up, {daughter_short}. This one's named for you.
    >>> contempt 3
    >>> flag savoured_snub
-
oilman: God bless these honest labours, and all of you. That's the lot. There's lemonade.
>>> use hands rig 1 turn "Start the well"
>>> explore "Start the well"
>>> sound engine "The engine catches"
>>> sound crowd "Applause"
>>> influence 5
Everybody claps. It takes one man a little longer than the rest to begin.
>>> land wells=5 weeks=5 "Keep drilling: five wells"

>>> place field
>>> cast oilman stage oilman
>>> cast associate stage2 associate
>>> play oilman limp
>>> stopsound
>>> music dread
associate: It was in the cellar, under the rotary. Nobody saw it. He was down there on his own.
oilman: What was his name?
associate: Joe Gundersen. He'd been with us three weeks.
* [Go and tell his people yourself]
    oilman: Where's his bed? I'll write to them. No... I'll go.
    >>> flag told_family
    >>> trust 4
    >>> contempt -2
    It takes a day there and a day back. Nobody at that door is unkind to him, which he had not prepared for.
* [Send {associate_short} with the money]
    oilman: Send his pay, and three months on top. See it's in an envelope.
    associate: And if they ask how?
    oilman: They'll ask how much.
    >>> trust -4
    >>> contempt 3
-
>>> cast preacher shack preacher
preacher: I am sorry for your man. I can't help thinking of that afternoon.
preacher: It was such a small thing I asked.
oilman: A cable broke.
preacher: Yes. That's what it was that broke.
>>> influence 8

>>> place church
>>> cast preacher altar preacher
>>> cast elder altar2 elder
>>> cast townsman side1 townsman
>>> cast townswoman side3 townswoman
>>> cast oilman door oilman
>>> play oilman limp
>>> music hollow
>>> sound hymn "A hymn, ragged"
>>> look side1 "Look at the wall :: There is a list of what everyone has given. His own name is on it, with nothing after it yet."
>>> walk aisle "Find a seat"
preacher: Who has hold of your hands, sister?
elder: The arthritis, {preacher_short}. Since the winter.
preacher: That's its Sunday name. I asked who.
He lets the silence do what the derrick does: go down, and down, until something answers.
* [Watch his hands]
    He never touches the bad knuckles. He holds her by the wrists, where it doesn't hurt.
* [Watch the crowd]
    Row by row they lean. He isn't looking at the woman at all. He's looking at the rows.
* [Watch the old woman]
    She wants it so badly that she would be ashamed to disappoint him.
-
preacher: Get out. I'll not ask you nicely. I'll follow you down the road in my stockings. GET OUT, ghost!
>>> sound crowd "Shouting, weeping"
>>> shake
elder: Oh. Oh, they're warm.
preacher: They're warm! Dance with me, {elder}!
It is as good as anything he has done himself in a town hall. He knows what it cost to learn.
>>> walk door "Leave"
preacher: Mr. {oilman_short}! Did you enjoy it?
* ["You've a gift."]
    oilman: You held that pause a long time. I'd have lost my nerve.
    For a second, {preacher_short} looks simply delighted.
* ["She'll hurt again by morning."]
    oilman: What will you tell her in the morning?
    preacher: That it's a hard ghost. What do you tell them?
    >>> contempt 2
-
>>> next
-> END
