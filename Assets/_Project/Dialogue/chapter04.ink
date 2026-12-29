INCLUDE common.ink
// The Gusher, 1911.

>>> place field
>>> cast oilman shack oilman
>>> cast son rig son
>>> cast associate stage2 associate
>>> play oilman limp
>>> title "The Gusher"
>>> music work
{son} is up on the edge of the doghouse roof with his legs over, where he can see down the well. It's the best seat in the county and he has earned it.
son: It's making a different noise!
associate: He's right, you know. Listen to that.
>>> walk stage "Listen"
>>> use hands valve1 3 turn "Close the valve"
>>> use hands valve2 3 turn "Close the valve"
>>> shake
>>> explore "Shut her in: close both valves"
associate: Pressure's wrong. Pressure's all wrong...
>>> stopsound
>>> wait 1
>>> sound blast "The well blows"
>>> shake

>>> place blowout
>>> cast son wreck son
>>> pose son down
>>> cast oilman start oilman
>>> cast associate crew2 associate
>>> play oilman limp
>>> sound gusher "Oil roaring into the air"
>>> music dread
>>> shot wide
>>> falling timber 2.2
>>> walk wreck "Get to {son}"
>>> shot close
His mouth is moving. He's shouting the same thing again and again, and he can't tell that he's shouting.
son: Where's the noise? Where's it gone? Where am I?
>>> shot normal
>>> take son person wreck "Lift him"
>>> use son shack 1 place "Put him down"
>>> explore "Carry him to the shack"
>>> safe
>>> shot close
>>> sound blast "The gas lights"
>>> fire derrick
>>> shake
>>> pose son sit
Behind them the derrick goes up like a struck match, and the whole valley turns the colour of brass.
The boy has hold of his sleeve.
associate: {oilman_short}! We need you! It'll take the tank!
* [Stay with him]
    >>> flag stayed
    >>> kinship 5
    >>> hold 5 "Stay"
    He puts his hand on the boy's chest and presses, so there's one thing at least that can be felt.
    associate: {oilman_short}! For God's sake!
    There is still the sleeve.
* [Look at the fire]
    It is two hundred feet high. It is an ocean, standing on its end, and it's his.
-
>>> drag son crew 2 "Pull your sleeve free"
>>> kinship -15
son: Don't go! Don't... Dad!
{has("stayed"): oilman: Stay there. I'll come back. {son}. I'll come back.|oilman: Stay there.}
The boy watches his lips and gets none of it.
>>> walk crew "Go to the fire"
>>> music triumph
associate: Is he all right? The boy?
* ["No. He isn't."]
    oilman: No. He isn't.
    >>> flag said_no
* ["Look at it, {associate_short}."]
    oilman: Look at it. All my life I've dug for that by the cupful.
    associate: I asked you about the boy.
    >>> contempt 6
-
>>> shot normal
>>> flare fire1 fire2
>>> falling timber 2.6
>>> take water bucket water "Pick up a bucket"
>>> take water bucket water "Pick up a bucket"
>>> use water throw1 1 pour "Throw the water"
>>> use water throw2 1 pour "Throw the water"
>>> explore "Keep it off the tank: put out both fires"
{slips() > 1: associate: Your coat's alight, {oilman_short}! Stand still!}
associate: Water won't touch it. We'll have to take the air off it.
>>> flare fire3
>>> take charge dynamite powder "Pick up the dynamite"
>>> use charge charge 1 place "Set the charge"
>>> walk clear "Get clear"
>>> safe
associate: Clear! Everybody clear!
>>> sound blast "Dynamite"
>>> clear dynamite
>>> shake
>>> firesout
>>> stopsound
>>> music off
>>> shot wide
>>> wait 2
It goes out all at once, like a lamp. Nobody cheers. They're all black from head to foot, and nobody can tell which of them is the boss.

// One minute as the boy.
>>> place shed
>>> deaf on
>>> cast son bed son
>>> cast oilman door oilman
>>> play son
>>> shot close
>>> wait 2
There is a doctor's bag. There was a doctor.
The lamp shakes when anyone crosses the floor. That's how you know someone's there.
>>> walk chair "Touch the lamp"
>>> move oilman chair
>>> wait 1
He is talking. His face is doing the face it does for landowners.
oilman: You'll be right as rain. They've got a man in the city for this.
* [Put your hand on his throat]
    It hums. You had forgotten that he hums.
    >>> kinship 5
    >>> flag felt_voice
* [Turn to the wall]
    The floor shakes for a while. Then it doesn't.
    >>> kinship -4
-
>>> look door "Try the door :: It opens. You knew it would. You only wanted to feel it shut."
>>> walk window "Go to the window"
Everything out there is hammering, and none of it makes a sound.
>>> wait 2
>>> deaf off

>>> place field
>>> cast oilman stage oilman
>>> cast associate edge associate
>>> cast preacher start preacher
>>> play oilman limp
>>> sound engine "Pumps"
>>> move preacher crowd1
preacher: {kept("ChurchBonus"): The church is grateful for its money. I've come about the rest of what's owed.|I have come for the church's five thousand dollars.}
oilman: Have you.
preacher: When you've a moment. I can see you're proud today.
* [Hit him]
    >>> flag beat_preacher
* [Ask him about the boy]
    oilman: You do hands. Do you do ears?
    preacher: That isn't how it...
    oilman: I had a boy who could hear. You were a mile off. Where was it, that day? Where were you keeping it?
    preacher: Mr. {oilman_short}, I'm asking you as a friend...
-
>>> sound crack "A slap"
>>> shake
oilman: Heal him! Go on! Go and put your hands on him, and heal him!
{skip():
    What follows is short, and ugly. When it's over the preacher is lying face down in the oil and the mud, in front of everyone he has ever prayed for.
- else:
    >>> pose preacher kneel
    >>> shot close
    >>> drag preacher edge 2 "Drag him"
    >>> sound thud "Mud"
    >>> pose preacher down
    preacher: Please... please...
    There's a pool where the well ran over. He puts the young man's face in it, and holds it there until the word stops.
}
>>> contempt 6
>>> influence 8
>>> trust -3
>>> shot wide
Forty men have found something to look at on the ground.

>>> place table
>>> cast rancher father rancher
>>> cast daughter child daughter
>>> cast preacher eldest preacher
>>> stopsound
>>> music dread
That evening, at the {rancher_short} table, {preacher_short} has not washed.
rancher: {preacher_short}. Your face, son.
preacher: You let him in.
rancher: He's an honest...
preacher: You let him IN! He came to your door with a story about birds, and you gave him water!
>>> sound crack "Crockery"
>>> shake
preacher: You're a stupid man, Father. You've been stupid all your life, and you thought it was goodness.
>>> pose rancher down
The girl has put her hands over her ears. It is a thing she has seen {son} do.
>>> wait 2
>>> next
-> END
