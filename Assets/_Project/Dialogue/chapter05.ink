INCLUDE common.ink
// Henry, 1911.

>>> place field
>>> cast oilman shack oilman
>>> cast associate stage2 associate
>>> play oilman limp
>>> title "{brother}"
>>> sound engine "Pumps"
associate: There's a man to see you. He's walked from the railway. He says he's family.
oilman: I haven't any.
>>> cast brother start brother
>>> walk crowd1 "See who it is"
brother: {oilman}? You won't know me. My name's {brother}. I believe I'm your brother. By a different mother.
He holds out a letter, folded so often that it's coming apart in squares.
brother: Your father's dead. I thought you'd want to be told by somebody.
* [Read the letter]
    It has the right street in it. It has the right names. He reads it twice for what's wrong with it.
    >>> flag read_letter
* [Read the man]
    Good hands, no work on them lately. He stands like somebody waiting to be asked to leave.
    >>> flag read_man
-
oilman: What is it you want?
brother: Nothing. Work. I'd like to be where somebody knows my name.
oilman: Then you'd better eat something.
>>> move brother shack
On the step, {son} is watching the man's mouth. He has got very good at mouths.

>>> place home
>>> cast oilman table oilman
>>> cast brother table2 brother
>>> cast son boybed son
>>> pose son down
>>> play oilman limp
>>> music hollow
>>> shot close
>>> sound crickets "Crickets"
They've drunk about half the bottle. The boy is asleep, or facing the wall.
oilman: Are you an envious man, {brother}?
brother: I don't think I am. No.
oilman: I've a thing in me that keeps score. Somebody else does well, and I feel it as a hand in my pocket.
* ["I don't like people much."]
    oilman: Show me a stranger and I'll show you what he's after. I've not been wrong yet. You'd think a man would enjoy it.
    >>> contempt 3
* ["I'd like to stop."]
    oilman: I'd like to have enough one day. To go somewhere with a wall round it, and not have to be pleasant.
    brother: How much is enough?
    oilman: I'll let you know.
-
oilman: I've been the only one in every room I ever stood in.
He laughs at how it came out. It is a long time since he's said a thing without knowing first what it was for.
{has("read_letter"): brother: You used to talk about a house, the letters said. By the water.|brother: You always were a talker. So they said at home.}
* [{contempt() >= 75:LOCKED }"I'm glad you came."]
    oilman: I'd got used to setting one cup out. I'm glad there's two.
    >>> contempt -3
    >>> flag glad_brother
* ["Finish your drink."]
    oilman: Finish your drink.
-
>>> land wells=6 weeks=5 "Work the field with {brother} beside you: six wells"

// As the boy.
>>> place home
>>> deaf on
>>> cast brother brotherbed brother
>>> pose brother down
>>> cast oilman boybed oilman
>>> pose oilman down
>>> cast son table son
>>> play son
>>> music off
>>> shot close
>>> wait 1
Everyone is asleep. You can tell by their backs.
The new man keeps his bag under the table by the wall. He moves it when you look at it.
>>> walk trunk "Look in his things"
>>> hold 2 "Open the bag"
There is a book, all in handwriting. There is a photograph of two men, and one of them is him.
* [Look at the other man]
    The other one has a thin face and a blanket round him. It says {brother} underneath. It's underneath the wrong man.
    >>> flag boy_knows
* [Look at the book]
    You can't read much of it. But the writing in front is careful, and the name at the back is scratched, as if somebody had been practising it.
    >>> flag boy_knows
-
You could wake him. You could pull his sleeve, and point, and he'd do the face.
There's the lamp.
>>> take lamp lamp table "Take the lamp"
>>> use lamp brotherbed 1 pour "Tip out the oil"
>>> walk door "Stand back"
>>> fire brotherbed
>>> shake
>>> wait 1
It is the first thing in months that everyone has turned round for.
>>> pose brother stand
>>> pose oilman stand
>>> move oilman door
>>> wait 2
>>> deaf off

>>> place field
>>> cast oilman stage oilman
>>> cast brother stage2 brother
>>> cast son crowd4 son
>>> play oilman limp
>>> music dread
>>> sound wind "Wind through a burnt wall"
brother: He might have killed us both.
oilman: Yes.
brother: What'll you do with him?
{has("boy_knows"): The boy is pointing at {brother}. He has been pointing at him since it got light.|The boy won't look at either of them.}
* [Ask {son} why]
    oilman: Why? Why would you do that?
    He says it slowly, with his whole face. The boy answers with his hands, and there's nobody there who can read them.
    >>> flag asked_why
* [Don't ask]
    oilman: There's a school up in San Francisco. For the ones who can't hear.
-
oilman: We're going on a trip, you and I. Just the two of us. Would you like that?
{has("asked_why"): For the first time in weeks {son} nods.|{son} reads "trip". He reads "two of us". He goes to get his cap.}

>>> place station
>>> cast oilman start oilman
>>> cast son platform son
>>> cast conductor step2 townsman
>>> play oilman limp
>>> music hollow
>>> sound train "A train, waiting"
>>> shot normal
>>> look step2 "Look at the carriage :: Second class. He asked for first, and then he asked how far it was."
>>> walk platform "Walk him to the carriage"
>>> move son step
{son} has the window seat. He's put his cap on the other one, to keep it.
>>> walk step "Sit with him"
>>> shot close
>>> pose son sit
* [Tell him]
    oilman: I'm no good at this. They'll know what to do with you there. I don't.
    He has turned his face to the window to say it. There's no way the boy could have seen.
    >>> flag told_window
* ["I'll just speak to the conductor."]
    oilman: Wait here. I'm going to speak to the conductor. I'll be one minute.
    {son} holds up a finger. One.
    >>> flag one_minute
-
>>> sound whistle "The whistle"
conductor: Are you travelling, sir?
He has to do it himself. It's only a step.
>>> walk away "Step off the train"
>>> shot wide
>>> sound train "The train moves"
>>> move son platform
>>> kinship -25
>>> son away
Somebody is hitting the inside of a window with the flat of his hand. He keeps walking. It's a perfectly even walk, except for the leg.
>>> wait 3
>>> hide son

>>> place hall
>>> cast oilman floor1 oilman
>>> cast rival_agent front rival_agent
>>> cast associate door associate
>>> play oilman limp
>>> music off
>>> sound room
>>> walk floor3 "Hear them out"
rival_agent: I'll be plain. {rival_company} will give you a million dollars for the lot. Today.
oilman: And what would I do with myself?
rival_agent: Whatever you pleased. You'd be a rich man. You could look after your boy.
It goes very quiet.
* ["Say that again."]
    oilman: Say that again.
    rival_agent: I only meant that a father...
* ["Did you ask about my boy?"]
    oilman: Are you telling me how to raise my son?
    rival_agent: Mr. {oilman_short}, I was offering you a kindness.
-
oilman: I know where you people stay. I've a razor, {rival_agent_short}, and I don't sleep much. Lock your door tonight.
rival_agent: You're out of your mind.
oilman: You gave me advice about my house. That's some about yours.
>>> contempt 5
>>> walk door "Leave"
associate: That was a million dollars, {oilman_short}!
oilman: They'd own the road to the sea, and charge us for walking on it. {pipeline_partner} wants oil at the coast. So we'll build them a pipe.
associate: A hundred miles of it?
oilman: It's downhill.

>>> place coast
>>> cast oilman start oilman
>>> cast brother view2 brother
>>> play oilman limp
>>> music tender
>>> sound wind "Wind off the sea"
>>> title "The coast"
>>> take stake stake stakes "Pick up the stakes"
>>> use stake line1 2 place "Drive a stake"
>>> use stake line2 2 place "Drive a stake"
>>> use stake line3 2 place "Drive a stake"
>>> explore "Mark out the pipeline"
>>> walk view "Look at the sea"
brother: There it is, then.
oilman: I'd build it there. On that rise. Like the Hadley house at home. You remember the Hadley house?
brother: Oh... yes. I do.
oilman: We used to go up in the loft there, after the harvest supper, with the two sisters.
brother: Yes. That'd be nice.
He's a second late. He has smiled where another man would have laughed.
* [Let it go by]
    oilman: Yes. It would.
    It doesn't go by. It goes in, and sits down.
* [Ask him the name of the girl]
    oilman: What was she called? The elder one.
    brother: It's a long time ago now, {oilman_short}.
    oilman: Isn't it.
    >>> flag tested_brother
-
>>> music dread
>>> wait 1
The tide comes in. Neither of them says anything else about home.

>>> place hills
>>> cast oilman start oilman
>>> cast brother fire2 brother
>>> pose brother sit
>>> play oilman limp
>>> music dread
>>> sound crickets "Crickets, a low fire"
>>> walk fire "Sit across from him"
>>> shot close
The gun is on his knee. It has been there for a while before the other man sees it.
oilman: What was the name of the farm next to ours?
brother: ...I don't remember.
oilman: Who are you?
brother: Nobody. I'm nobody. Please.
oilman: Where's my brother?
brother: Dead. It was his lungs. We met in King City, and we worked a while, and he used to talk about you. He hadn't the money to come. I had his book, that's all. I read about you in his book.
brother: I never took anything. I did the work you gave me. I'm your friend, aren't I? {oilman_short}? I just wanted...
{has("glad_brother"): brother: You said you were glad.}
* [Let him finish]
    brother: I just wanted to be let in somewhere.
    It is the truest thing anyone's said to him all year.
* [Don't]
    oilman: That's enough.
-
There is a way to put the gun down. He can see it quite clearly, and how far off it is.
{skip():
    He doesn't put it down.
    >>> pose brother down
- else:
    >>> shot wide
    >>> hold 4 ""
    >>> sound gun "A shot"
    >>> pose brother down
    >>> stopsound
}
>>> contempt 12
>>> flag killed_brother
>>> music off
>>> wait 3
>>> shot high
>>> take shovel shovel tools "Pick up the shovel"
>>> use shovel dig 5 dig "Dig"
>>> explore ""
>>> hide brother
It takes until the fire is out.
>>> take diary book fire2 "Pick up the book"
>>> explore ""
>>> shot close
>>> music tender
There's the book. The real one's handwriting leans to the left, like his father's.
"I'm told he's done well," it says. "I should like to have seen it."
>>> hold 5 "Read"
>>> stow
He makes a sound he doesn't recognise. It goes on for some time.
* [Keep it]
    >>> flag diary_keep
    He puts it inside his coat, on the side he sleeps on.
* [Bury it with the wrong man]
    >>> flag diary_bury
    Somebody ought to have a name down there. It may as well be that one.
* [Burn it]
    >>> flag diary_burn
    It takes a moment to catch. Then every page turns itself, one after another, as if someone were looking for something.
-
>>> wait 2
>>> next
-> END
