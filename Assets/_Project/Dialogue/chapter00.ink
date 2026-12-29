INCLUDE common.ink
// The Shaft, 1898. No dialogue, and no text beyond prompts.

>>> place shaft
>>> cast oilman start oilman_miner
>>> play oilman
>>> title "1898"
>>> shot close
>>> take pick pickaxe tools "Pick up the pick"
>>> use pick vein 4 strike "Break the rock"
>>> explore "Open the vein"
>>> sound crack
>>> wait 1
>>> take charge dynamite powder "Pick up the dynamite"
>>> use charge vein 1 place "Set the charge"
>>> explore "Blast the vein"
>>> walk ladder "Climb out"
>>> shot normal
>>> climb rungs 1.2 "Climb"
>>> sound blast "Explosion below"
>>> clear dynamite
>>> shake
>>> climb rungs 2.4 "Climb"
>>> sound crack "Wood splits"
>>> shake
>>> fall oilman bottom
>>> sound thud "He falls"
>>> shot close
>>> wait 3
>>> hold 3 "Breathe"
>>> flag limp
>>> play oilman crawl
>>> falling rock 2.4
>>> take ore ore ore "Take the ore"
>>> walk rope "Crawl to the rope"
>>> safe
>>> climb rope 3 "Pull yourself up"

>>> place desert
>>> cast oilman start oilman_miner
>>> pose oilman down
>>> play oilman crawl
>>> shot wide
>>> music hollow
>>> wait 2
>>> take canteen canteen mid "Reach the canteen"
>>> explore "Drag yourself on"
>>> hold 2 "Drink"
>>> stow
>>> walk far "Keep going"
>>> hold 3 "Rest"
>>> walk office "Keep going"

>>> place assay
>>> cast clerk clerk townsman
>>> cast oilman floor oilman_miner
>>> pose oilman down
>>> play oilman crawl
>>> carry ore ore
>>> shot normal
>>> sound door "The door swings"
>>> wait 2
>>> use ore counter 1 place "Put down the ore"
>>> explore "Have it weighed"
>>> sound thud "Ore on the floorboards"
>>> wait 1
>>> shot close
>>> hold 1 "Sign the claim"
>>> music off
>>> wait 2
>>> next
-> END
