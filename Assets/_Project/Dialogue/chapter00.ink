INCLUDE common.ink
// The Shaft, 1898. No dialogue, and no text beyond prompts.

>>> place shaft
>>> cast oilman start oilman_miner
>>> play oilman
>>> title "1898"
>>> shot close
>>> walk vein "Work the vein"
>>> sound thud "Pick on rock"
>>> rig 4 "Swing the pick"
>>> sound crack
>>> wait 1
>>> rig 2 "Set the charge"
>>> walk ladder "Climb out"
>>> shot normal
>>> sound blast "Explosion below"
>>> shake
>>> wait 2
>>> haul 12 "Climb"
>>> sound crack "Wood splits"
>>> shake
>>> move oilman bottom
>>> pose oilman down
>>> sound thud "He falls"
>>> shot close
>>> wait 3
>>> hold 3 "Breathe"
>>> flag limp
>>> pose oilman kneel
>>> haul 14 "Pull yourself up the rope"

>>> place desert
>>> cast oilman start oilman_miner
>>> pose oilman down
>>> play oilman crawl
>>> shot wide
>>> music hollow
>>> wait 2
>>> haul 12 "Drag yourself on"
>>> move oilman mid
>>> haul 12 "Keep going"
>>> move oilman far
>>> hold 3 "Rest"
>>> haul 14 "Keep going"
>>> move oilman office

>>> place assay
>>> cast clerk clerk townsman
>>> cast oilman floor oilman_miner
>>> pose oilman down
>>> play oilman
>>> shot normal
>>> sound door "The door swings"
>>> wait 2
>>> sound thud "Ore on the floorboards"
>>> hold 3 "Hold out the ore"
>>> wait 1
>>> shot close
>>> rig 1 "Sign the claim"
>>> music off
>>> wait 2
>>> next
-> END
