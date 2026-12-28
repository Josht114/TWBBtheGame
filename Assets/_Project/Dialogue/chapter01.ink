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
>>> walk rig "Take the drill"
oilman: Stand off. Let me hear it.
>>> drill 10 "Keep the pressure steady"
{slips() > 2: worker2: Easy! You'll strip the line, boss.}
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
>>> hold 4 "Hold him"
The crying thins out.
* [Hold him a while longer]
    >>> flag held_baby
    >>> hold 5 ""
    Neither of them is in a hurry. The light goes off the derrick a rung at a time.
* [Put him down and get back to work]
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
