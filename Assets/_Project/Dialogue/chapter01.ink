INCLUDE common.ink
// The Partner, 1902.

>>> place camp
>>> cast oilman start oilman
>>> cast worker crew worker
>>> cast worker2 rig worker2
>>> play oilman limp
>>> title "1902"
>>> music work
worker: She's turning sweet this morning. You want to feel her?
worker2: He wants to feel her. Look at him.
>>> take pipe drill_pipe pipes "Pick up a length of pipe"
>>> take pipe drill_pipe pipes "Pick up a length of pipe"
>>> use pipe rig 1 give "Fit the pipe"
>>> use pipe rig 1 give "Fit the pipe"
>>> look engine "Look at the engine :: It came sixty miles by wagon and it has a crack in the block. He listens to it the way other men listen to a cough."
>>> look cradle "Look in the crate :: Somebody has lined it with a coat. Somebody has taken the nails out first."
>>> explore "Go deeper: add two lengths of pipe"
oilman: Stand off. Let me hear it.
>>> use hands valve 3 turn "Open the valve"
>>> explore "Bring her in"
worker: That's black on the bit. That's no water.
>>> sound gusher "Oil rising in the pipe"
>>> shot close
He puts his palm flat to the casing, the way another man would quiet a horse.
worker: My boy's over in the shade there. First thing he ever sees'll be this.
oilman: What do you call him?
worker: Haven't settled it. His mother had the names.
oilman: Then settle it tonight. A thing ought to be called something.
>>> walk edge "Check the tank"
>>> sound crack "A timber gives"
>>> shake
worker2: Heads! Above you!
>>> sound thud "Iron falls"
>>> hide worker
>>> music dread
>>> shot wide
>>> wait 2
The engine goes on turning for a while, since nobody has told it to stop.
worker2: He's gone. He never even looked up.
oilman: Shut down the engine.
>>> stopsound
>>> sound wind "Wind"
>>> wait 1
Across the yard, in a crate lined with a coat, something starts to cry.
>>> walk cradle "Go to the child"
>>> shot close
>>> music tender
worker2: There's a county home. I could take him Sunday.
* [Say nothing. Pick him up.]
    He weighs less than a bucket of nails.
* [{oilman_short} looks at his hands first]
    There is oil in every crease of them. He wipes them on his shirt, and then on his shirt again.
    >>> kinship 3
-
>>> carry son bundle
>>> hold 4 "Hold him"
The crying thins out.
* [Hold him a while longer]
    >>> flag held_baby
    >>> walk crew "Walk with him"
    Neither of them is in a hurry. The light goes off the derrick a rung at a time.
* [Put him down and get back to work]
    >>> stow
    There are two hours of daylight left, and there is oil.
    >>> contempt 3
-
worker2: So what'll I tell the county?
oilman: Tell them there's no child here but mine.
worker2: And his name?
oilman: {son}.
>>> wait 1
>>> music off
>>> next
-> END
