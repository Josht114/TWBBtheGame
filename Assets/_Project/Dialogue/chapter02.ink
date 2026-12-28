INCLUDE common.ink
// The Oilman, 1911.

>>> place hall
>>> cast oilman front oilman
>>> cast son beside son
>>> cast townsman floor1 townsman
>>> cast townswoman floor2 townswoman
>>> cast elder floor3 elder
>>> play oilman limp
>>> title "1911"
townswoman: We've had two of you people this month already.
* [Speak plainly]
    oilman: Then you've heard two men tell you what they'd buy. I'll tell you what I'd build.
* [Bring {son} forward]
    oilman: This is my partner. He's nine. He'd like me to be brief, as we've not had supper.
    There is a laugh, a warm one. {son} has learned to wait for it before he smiles.
    >>> kinship -3
    >>> flag showed_son
-
townsman: The last fellow said he had a rig a day away.
oilman: The last fellow rents his rig. Mine's on a flatcar at the siding. My own men, my own tools. When something breaks I'm there, because I've nowhere else to be.
elder: And what becomes of us, once you've had it?
* [Promise them the earth]
    oilman: A road first. Then a school at the end of it.
    elder: That's a good deal of earth, Mr. {oilman_short}.
* [Admit what you are]
    oilman: You'll be better off than you were. So will I. I'll be better off by more, and I won't insult you by hiding it.
    elder: Well. That's new.
    >>> contempt -3
-
The room begins to argue with itself. It goes on until everyone wants something different.
* [Walk out]
    oilman: You don't need me. You need a week and a referee. Good night.
* [Give them one more minute]
    oilman: One voice. Pick one of you, and I'll talk to that one.
    They cannot pick one.
-
>>> walk door "Leave"

>>> place office
>>> cast oilman desk oilman
>>> cast son son son
>>> play oilman limp
>>> sound crickets "Crickets"
>>> music hollow
{has("showed_son"): son: Was I good tonight?|son: They'd have signed, if you'd let me stand up.}
* [{contempt() >= 60:LOCKED }"You were the best of us."]
    oilman: You were the best of us. I only did the arithmetic.
    >>> kinship 6
    >>> flag kind_office
* ["You were useful."]
    oilman: You were useful.
    son: That's good, though?
    oilman: That's good.
-
>>> sound door "Knocking"
>>> cast informant door informant
informant: Mr. {oilman}? I'm told you pay for places.
oilman: I pay for oil. Places I've got.
informant: What if a man knew where it came up on its own? Out of the ground. You could dip a cup.
* [Offer him money at once]
    oilman: Five hundred dollars if it's true. If it isn't, I've got your face.
* [Make him wait]
    He lets the boy hear the crickets for a time.
    informant: I'd want five hundred. I'm not asking to be liked.
    oilman: Good. That's saved us an hour.
-
informant: It's my father's ranch, at {town}. He thinks it spoils the water. He's prayed over it.
oilman: Who else knows?
informant: My brother {preacher_short}. We came the same hour, he and I. You'll think you're looking at me.
informant: You won't be.
>>> hide informant
son: Is he sad?
oilman: He's paid. It's quicker.
son: What do we tell the people there?
oilman: That we're after quail.

>>> place ranch
>>> cast oilman camp oilman
>>> cast son start son
>>> cast rancher porch rancher
>>> cast daughter yard daughter
>>> play oilman limp
>>> music off
>>> title "{town}"
>>> sound wind "Wind over dry ground"
rancher: You're welcome to the birds. We don't see many.
rancher: There's water, though it's a haul. My girls'll bring some.
>>> move daughter field
daughter: Is he really your partner?
son: Half.
daughter: Which half?
>>> follow son
>>> walk field "Walk out with {son}"
* [Teach him to read the ground]
    oilman: What do you see?
    son: Dirt.
    oilman: Look at it as if it owed you money.
    He crouches. He looks for a good long time, the way he has been looked at.
    son: The grass is dead in a line. As if something's been poured.
    >>> kinship 6
    >>> flag kind_quail
* [Go on ahead of him]
    The boy's boots hurry to keep up, then stop trying.
    >>> kinship -3
-
>>> walk seep "Follow the line"
>>> shot close
>>> sound water "Something thick, bubbling"
>>> music work
son: It's on my shoe.
oilman: Leave it on. That's the most expensive shoe in California.
son: Are we going to tell him?
* ["We'll tell him what it's worth to him."]
    oilman: We'll tell him what the ranch is worth to him. That's an honest number.
    son: But not what it's worth to us.
    oilman: He'll have no trouble finding out. I'll be the one with the derrick.
* ["No."]
    oilman: No.
    >>> contempt 2
-

>>> place table
>>> cast rancher father rancher
>>> cast preacher eldest preacher
>>> cast daughter child daughter
>>> cast oilman guest oilman
>>> play oilman limp
>>> music off
>>> sound room
rancher: A man wants a quiet place for the boy's lungs, he says. For quail.
preacher: There are no quail, Father.
It is the face from the office, with someone else looking out of it.
preacher: There's oil. He's had it on his boots since four o'clock.
* [Look surprised]
    oilman: Is there. Well now.
    preacher: You do that nicely. I would like to learn it.
* [Don't trouble to]
    oilman: You've good eyes. I'd a good deal rather deal with good eyes.
-
preacher: The land is my father's to sell. But I have a church, and it meets under a tarpaulin.
oilman: How much is a roof?
preacher: Five thousand dollars.
rancher: {preacher_short}...
preacher: He won't haggle over it, Father. Watch him. He's working out how long he can take to pay.
oilman: When the first well comes in, your church has five thousand dollars.
preacher: You'll say that again tomorrow, please, in daylight.
>>> influence 3
>>> land own=2 wells=1 "Win over {rancher}, buy one more property, and drill your first well"

>>> place field
>>> cast oilman stage oilman
>>> cast son stage2 son
>>> cast associate shack associate
>>> play oilman limp
>>> shot wide
associate: Well, it's a derrick. You can see it from the church. I expect that was the idea.
associate: We're boxed in on one side, though. {holdout}'s place, right in the middle. He won't sign and he won't say why.
son: He told the store he wants you to come and ask him yourself.
* [Say you'll go]
    oilman: Then I'll go and ask him.
    >>> flag said_go
    >>> walk edge "Look toward the {holdout_short} place"
    It is a long walk, and the engine is making a noise it shouldn't. By dark he has forgotten it.
* [Let him wait]
    oilman: He can want.
    >>> flag ignored_holdout
-
On the porch across the way an old man sits facing the derrick. He doesn't wave. He seems to be counting.
>>> next
-> END
