INCLUDE common.ink
// The Baptism, 1911.

>>> place hills
>>> cast oilman fire oilman
>>> pose oilman down
>>> cast holdout fire2 holdout
>>> play oilman limp
>>> title "The Baptism"
>>> sound wind "Morning wind"
holdout: Mr. {oilman_short}. Mr. {oilman_short}, wake up. It's gone nine.
>>> hold 2 "Wake"
>>> pose oilman stand
holdout: I'm {holdout}. You've been wanting to see me.
{has("said_go"): holdout: You told your man you'd come up. I put coffee on.|holdout: I sent word I'd like to be asked. I don't believe that was a great deal.}
holdout: Your pipe's got to cross my land. There's no way round me. I've walked it.
oilman: Name a figure.
holdout: I've no use for a figure. I want to see you baptised.
oilman: I had that done as a baby.
holdout: It doesn't seem to have taken.
He has something wrapped in a cloth. He opens it only as far as he needs to. It's a pistol, cleaned.
holdout: I found this not far off. I expect you'd want it back.
* ["What is it you think you know?"]
    oilman: What is it you think you know?
    holdout: That you'd be better for telling it. To Him. I needn't hear.
* [Take the gun]
    He takes it. Neither of them mentions that the ground over there has been turned.
-
holdout: {preacher}'s church, this Sunday. Then you can have your pipe.

>>> place church
>>> cast preacher pulpit preacher
>>> cast holdout side2 holdout
>>> cast elder side1 elder
>>> cast townsman side3 townsman
>>> cast oilman door oilman
>>> play oilman limp
>>> music dread
>>> sound hymn "A full choir, now"
There are walls. There's glass in the windows. He paid for some of it, or he ought to have done.
preacher: Somebody's come a long way to be here this morning. It's a mile and a half, and it has taken him the best part of a year. Will he come up?
>>> walk altar "Go up"
>>> pose oilman kneel
>>> shot close
preacher: Lower. We all kneel here, whatever we own. That's right. Now look up.
preacher: You brought us a road, and we thanked you. You brought us noise and drink, and we put up with it. But there was a boy who used to hold your hat. Where's the boy?
* [Comply]
    oilman: I sent him away.
* [Deflect]
    oilman: He's at a very good school.
    preacher: That's not what I asked, and it isn't what He asked.
* [Mean it]
    oilman: He was hurt, and I couldn't stand to look at it.
-
preacher: Louder. Say it: "I left my boy."
* [Comply]
    oilman: I left my boy.
* [Deflect]
    oilman: I think they heard you, {preacher_short}.
    >>> sound crack "A slap"
    >>> shake
    preacher: That's for the devil. Not for you.
* [Mean it]
    oilman: I left my boy.
-
preacher: That's a voice for a bank! {elder} is eighty-one, and she's sat at the back!
He lets that one hang. He has learned to hold a pause.
* [Shout it, and be done]
    oilman: I LEFT MY BOY!
* [Shout it at him]
    oilman: I LEFT MY BOY! There! Is that what you want? I left him!
* [Shout it]
    oilman: I left him. I LEFT MY BOY!
-
>>> sound crack "A slap"
>>> shake
>>> sound crack "Another"
preacher: There's something in there that doesn't want to leave! Will you be rid of it? Will you?
* [Comply]
    oilman: Yes. I will.
* [Deflect]
    oilman: Get on with it, {preacher_short}. You've had your money's worth.
* [Mean it]
    oilman: ...Yes.
-
>>> hold 4 "Bow your head"
>>> sound water "Cold water"
>>> shake
>>> music triumph
>>> sound hymn "Singing"
Hands are pulling him up. Everyone wants to touch him. His face is wet, which it would be.
oilman: A hundred miles, for a wet shirt.
He says it so quietly that only {preacher_short} hears. {preacher_short} goes on smiling and shakes his hand, for the look of the thing.
>>> pose oilman stand
>>> influence 20
>>> trust 12
>>> walk door "Go out"
>>> land pipeline=1 "Build the pipeline to the coast"

>>> place coast
>>> cast oilman start oilman
>>> cast associate view2 associate
>>> play oilman limp
>>> music triumph
>>> walk view "Watch the first oil come through"
>>> sound gusher "Oil in the pipe"
associate: That's it, then. That's all the money there is.
oilman: Is it?
associate: You could stop. If you'd a mind.
He looks at the rise where the house was going to be.
oilman: Send for the boy.

>>> place ranch
>>> cast oilman yard oilman
>>> cast associate start associate
>>> play oilman limp
>>> music tender
>>> sound wind "Wind over dry grass"
>>> cast son start son
>>> son home
>>> shot wide
>>> walk field "Go to him"
>>> move son field
>>> shot close
>>> wait 1
oilman: Look at the size of you. Who said you could get so big?
>>> hold 4 "Hold him"
>>> sound thud "A small fist"
>>> shake
The boy hits him in the chest, and then in the face. It's the same hand that hit the window.
* [Let him]
    He stands there and has it. It's the least he has ever paid for anything.
    >>> kinship 8
* [Catch his wrist]
    oilman: All right. That'll do. That'll do.
    >>> kinship 2
-
>>> kinship 8
And then he doesn't let go of the coat.

>>> place hotel
>>> cast oilman table oilman
>>> cast son table2 son
>>> cast rival_agent rival rival_agent
>>> cast clerk rival2 associate
>>> play oilman limp
>>> music hollow
>>> sound room
There is a steak for the boy and whiskey for himself, and three men from {rival_company} at the next table but one.
oilman: See that man? He told me to look after you. Watch this.
>>> look door "Look at the door :: There are two ways out of the room, and he has counted them. The boy has too."
>>> walk middle "Go to their table"
* [Lean on the table]
    oilman: I look after my son. You see him? He's having a steak.
* [Put a napkin over your face]
    He talks to them through the linen, like a man in a sheet frightening children.
    oilman: I'm looking after my son now! Can you hear me, in there?
    >>> contempt 3
-
rival_agent: You've done very well, Mr. {oilman_short}. Congratulations.
oilman: You had a million dollars for me once. What would you give now? Go on. Say it so that the boy can see your mouth.
rival_agent: ...More than that.
It ought to feel better. {son} has stopped eating and is studying the tablecloth.

>>> place station
>>> cast preacher platform preacher
>>> cast elder step elder
>>> cast oilman away oilman
>>> play oilman limp
>>> music off
>>> sound train "A train, waiting"
{preacher_short} is going away to preach. There are two suitcases and a crowd. He has got a white hat from somewhere.
preacher: I'll be on the mission road till spring. Then I'm told there's a man in Los Angeles with a wireless set.
* [Lift your hat]
    The two of them look at each other over the heads. It's how you would look at a mirror you owed money to.
* [Turn away]
    He feels it between his shoulders all the way back to the car.
-
>>> sound whistle "The whistle"
>>> influence -10

>>> place ranch
>>> deaf on
>>> cast son yard son
>>> cast daughter field daughter
>>> cast interpreter camp interpreter
>>> cast oilman porch oilman
>>> play son
>>> music tender
>>> shot normal
The new teacher can talk with his hands. He says your hands were talking already, only nobody had told them the words.
>>> walk field "Show {daughter_short}"
You show her "bird". You show her "house". She does "oil", which she's made up, and it is so rude that you both have to lie down.
* [Teach her your name]
    You have one that's only yours. You give her that.
* [Teach her "listen"]
    It's a joke. She gets it. No one else ever has.
-
On the porch a man is watching your hands, trying to work out what's being said.
* [Wave him over]
    He lifts his hand. He doesn't come. But he does keep it up a while.
    >>> kinship 3
* [Go on talking]
    It's nice to have something he can't hear.
-
>>> wait 2
>>> deaf off
>>> next
-> END
