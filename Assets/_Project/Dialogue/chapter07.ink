INCLUDE common.ink
// The Mansion, 1927.

>>> skip_years
>>> place town
>>> deaf on
>>> cast son plot son_adult
>>> cast daughter church daughter_adult
>>> play son
>>> title "1927"
>>> music tender
{kept("School"):
    >>> prop school 0 8.5
    There's a school. The bell rings at eight. You put your hand on the post to feel it.
- else:
    {promised("School"): >>> prop school_shell 0 8.5}
    {promised("School"): It was going to be a school. There's a frame, and a good view through it.|Somebody drew a school here once, with a stick, in the dirt.}
}
>>> walk church "Marry her"
{daughter} says her vows out loud, for the room, and again with her hands, for you.
There's a telegram from your father. It's quite short, and he's got the date right.
>>> wait 1
>>> deaf off

>>> place mansion
>>> cast oilman desk oilman_old
>>> cast butler door butler
>>> play oilman limp
>>> music hollow
>>> shot wide
>>> sound room "A very large room"
{contempt() < 50:
    >>> prop sofa -5.6 3.4
    >>> prop table_cloth -2.6 3.4
}
{has("diary_keep"): >>> prop crate -3 3.9}
>>> sound gun "A shot, indoors"
>>> sound crack "China"
butler: That was the last of the blue ones, sir.
oilman: Set up the green.
>>> look front "Look at the floor :: There are eleven shell cases on the marble. The butler picks them up on Fridays."
>>> walk hall "Cross the hall"
{contempt() < 50: There are still a few good chairs. He sits in them in turn, so that they last.|He sold the furniture out of these rooms, or shot it. Nobody lights the lamps at that end.}
>>> walk window "Look round"
{
- has("diary_keep"):
    A book lies on the case by the wall, in a hand that leans to the left. The page is worn through at one line.
- has("diary_bury"):
    There's a pale square on the case by the wall, where one would put a book.
- else:
    There is a dish of ash by the wall. It's been cleaned a good many times since. He still calls it that.
}
{wells() >= 12: On the wall is a map of the field, so thick with pins that you couldn't put a finger between them.|On the wall is a map of the field, with a pin for every well. He knows the number of barrels in each.}
butler: Mr. {son} is here, sir. With his gentleman.
* ["Send him in."]
    oilman: Well, send him in.
* ["Which one is that?"]
    oilman: Which one's that?
    butler: Your son, sir.
    >>> contempt 1
-
>>> walk desk "Sit down"
>>> cast son door son_adult
>>> cast interpreter door interpreter
>>> move son front
>>> move interpreter front2
>>> wait 2
>>> shot close
>>> sound room
{son} speaks with his hands. The young man beside him says it aloud, a little behind, in someone else's voice.
interpreter: He says: thank you for seeing me. He says this is hard for him to say to you.
* [{contempt() >= 55:LOCKED }"Take your time."]
    oilman: Take your time.
    {son} looks at the interpreter to be sure he's got it right.
* ["Can't he say it himself?"]
    oilman: He can speak. I've heard him. I'd like to hear him do it.
    interpreter: He says he'd rather you understood him.
* ["I've a busy afternoon."]
    oilman: I've a busy afternoon.
    Behind him there's a bottle, and a gun, and a row of green plates.
-
interpreter: He says: Everything I know how to do, you showed me. I wanted to say so before the rest.
* [{contempt() >= 55:LOCKED }"I know you have."]
    oilman: I know you have. You had the eye for it.
    >>> flag soft_answer
* [Wait for the price]
    oilman: That's the opening. I know an opening. What's the number?
-
interpreter: He says: I'm going to Mexico, with {daughter_short}. I want to drill for myself. I want my own company.
oilman: Your own company.
interpreter: He says: I would rather keep you as my father than as my partner.
* [{contempt() >= 55:LOCKED }"I'll miss you."]
    What comes out isn't that.
    oilman: That makes you a competitor.
* ["That makes you a competitor."]
    oilman: You know what that makes you? A competitor.
* ["You're making a mistake."]
    oilman: I had you down for all this. The house, the lot. And you'd sooner bid against me.
-
interpreter: He says: no. It isn't like that.
oilman: It's exactly like that. It's never been like anything else.
{contempt() >= 55:
    * ["You're not my son."]
        -> orphan
    * ["You never were."]
        -> orphan
- else:
    * [{contempt() >= 0:LOCKED }"Don't go."]
        -> orphan
    * [Say the thing that can't be taken back]
        -> orphan
}

=== orphan ===
oilman: You're an orphan. Did you know that? I had you out of a crate.
Nobody interprets for a moment. The young man's hands have stopped.
oilman: Go on. Tell him. Folk will sell to a man with a boy. I needed a boy. You were cheaper than a good suit.
interpreter: ...He understood you, sir.
>>> kinship -20
{son} takes his time. When he does it, he does it with his voice. He hasn't used it in years, and it comes out flat and much too loud.
son: Then nothing of you is mine. That's the best news you ever gave me.
>>> music dread
>>> wait 1
>>> move son door
>>> move interpreter door
oilman: You came with the tools! Do you hear me? You were left over with the tools!
* [Shout it again]
    oilman: You're nobody's! There's nobody's name on you but the one I gave you!
* [Stop]
    He does stop. He finds he's still saying it.
-
{kinship() >= 45: At the door {son} turns round. He looks for a good long time, the way he was taught to look at ground.|{son} doesn't turn round at the door.}
{kinship() >= 45: >>> flag last_look}
>>> hide son
>>> hide interpreter
>>> music off
>>> shot wide
>>> wait 3
{
- has("kind_quail"): -> memory_quail
- has("kind_office"): -> memory_office
- has("felt_voice"): -> memory_voice
- else: -> memory_cradle
}

=== memory_quail ===
>>> place ranch
>>> cast oilman camp oilman
>>> cast son start son
>>> play oilman limp
>>> music tender
>>> walk field "Walk with {son}"
>>> move son field
>>> shot close
son: What does this one owe us?
oilman: That one? That's a rock. It's paid up.
The boy laughs so hard that he drops the gun. There were never any quail.
>>> hold 4 "Stay"
-> out

=== memory_office ===
>>> place office
>>> cast oilman desk oilman
>>> cast son son son
>>> play oilman limp
>>> music tender
>>> walk son "See if he's asleep"
>>> shot close
He's nine, and too long for the chair. He's been asleep since the second column of figures.
oilman: Best of us. Come on. Up.
>>> take son person son "Lift him"
>>> walk door "Carry him home"
He carries him all the way, though the boy woke up at the door, and they both know it.
-> out

=== memory_voice ===
>>> place shed
>>> cast oilman chair oilman
>>> cast son bed son
>>> play oilman limp
>>> music tender
>>> walk bed "Sit by him"
>>> shot close
The boy has his palm flat on his father's throat. So he hums. He doesn't know any songs. He hums the engine, the pump, the walking beam.
>>> hold 4 "Hum"
The boy falls asleep somewhere in the pump.
-> out

=== memory_cradle ===
>>> place camp
>>> cast oilman cradle oilman
>>> play oilman limp
>>> music tender
>>> shot close
It is a crate, lined with a coat. There's nobody else in the yard, and nobody to be a family man for.
>>> hold 1 "Pick him up"
>>> carry son bundle
>>> hold 4 "Rock him"
{has("held_baby"): He stays until the light's gone. There isn't a reason. He'd have found one, if anybody had asked.|He stays a minute longer than he needs to. He looks round to see if anybody saw.}
-> out

=== out ===
>>> wait 2
>>> music off
>>> next
-> END
