INCLUDE common.ink
// Finished, 1927.

>>> place alley
>>> cast oilman lane oilman_old
>>> pose oilman down
>>> cast butler door butler
>>> play oilman limp
>>> title "Finished"
>>> sound room "A clock, somewhere above"
butler: Sir. Sir, there's a visitor. It's {preacher}.
There is a plate on his chest, with half a steak on it. It seems he has been asleep since yesterday.
>>> cast preacher door preacher_old
>>> hide butler
>>> move preacher foul
>>> wait 2
preacher: {oilman_short}! Look at you. Sleeping in your own house, like a guest.
>>> hold 2 "Wake up"
>>> pose oilman stand
>>> shot normal
preacher: This is a wonderful thing to have downstairs. You always did think big. You'll have heard me on the wireless?
* ["I haven't got a wireless."]
    oilman: I haven't got one.
    preacher: No. Well, it's on Thursdays.
* ["I've heard you."]
    oilman: You've got louder.
    preacher: It's the microphone.
-
>>> walk bench "Sit down"
>>> pose oilman sit
>>> move preacher end
preacher: I've come with some business. Old {holdout} has passed, God rest him. A hundred last year. His grandson wants to go into pictures, and he'd like to sell.
preacher: It's the one tract you never drilled. I could speak for you. I would only want my signing bonus, and a little over.
* ["How much is a little?"]
    oilman: How much?
    preacher: A hundred thousand dollars. And the five I never had... with interest.
* ["Why would you do that for me?"]
    oilman: Why would you do that for me?
    preacher: We're such old friends.
-
He looks at the white suit. It has been cleaned a good deal. The shoes have been blacked over a split.
oilman: I'd like that. I'd like to work with you, {preacher_short}. There's just one thing you'd have to do for me.
preacher: Anything.

// The baptism again, the other way up.
>>> music dread
>>> shot close
oilman: I'd like to hear you say that you're a fraud.
preacher: I beg your pardon?
* [Gently]
    oilman: Say it's a trick. You've known it was a trick since you were a boy, and there's nobody up there. That's all.
* [As he once did to you]
    oilman: Look up to where He is. That's right. Now tell Him you made Him up.
    >>> flag mirrored
-
preacher: But that's a lie.
* [Wait]
    He holds the pause. He learned that from a master.
* ["So's the bonus, then."]
    oilman: Then there's no bonus. It's nothing to me.
-
preacher: ...I'm a fraud. There's no one there.
* ["Louder."]
    oilman: Louder. They can't hear you at the back.
* ["Say it as if you meant it."]
    oilman: You don't believe it. Say it so that I'd put money on you.
-
preacher: I'm a fraud! There's no one there!
* ["There's an old woman at the back who's gone deaf."]
    oilman: There's an old woman at the back, {preacher_short}. She's gone deaf.
    >>> flag mirrored
* ["Again."]
    oilman: Again.
-
>>> hold 3 ""
preacher: I'M A FRAUD! THERE'S NO ONE THERE! THERE'S NO ONE THERE!
It rings off the far wall, among the pins. He has a very fine voice.
>>> wait 2
preacher: ...Is that all right?
oilman: That was fine. That land's no good, you know. I've had it.
preacher: No one's ever drilled it.
oilman: No. Come here. I'll show you.

// The player's own wells, year by year.
>>> replay "Year by year"

>>> place alley
>>> cast oilman bench oilman_old
>>> cast preacher end preacher_old
>>> play oilman limp
>>> music dread
>>> shot close
oilman: You see fences. There aren't any, down there. It's all the one room.
oilman: {holdout_short} owned a door. I've had my hand in at every window for sixteen years. I took it a barrel at a time, and he sat on his porch and watched me, and said it was a dry year.
preacher: It's... all gone?
oilman: Every night, while you were saying your prayers.
>>> pose preacher kneel
preacher: I need it, {oilman_short}. I put the church's money into shares, and then I put in more to get it back. There's nothing left. There's a man coming on Monday. Look, I'm on my knees...
* ["What about your brother?"]
    oilman: You should have asked {informant}. He drills for himself now, up the coast. He's got a yard full of trucks with his name on them. He writes me a very civil letter at Christmas.
* ["You were the wrong one."]
    oilman: There were two of you born that hour, and one of you was the prophet. He stood in my office and told me the future for five hundred dollars. It was all true. That was {informant_short}.
-
preacher: Don't. Please don't. Your boy married my sister. That makes us something, you and I. That makes us family...
>>> pose oilman stand
>>> contempt 10
The word goes across the room and doesn't come back.
>>> sound pins "Pins go over"
>>> pose preacher stand
>>> move preacher pins
{skip():
    There's a pin by the lane. What happens doesn't take long, and nobody is there to see it.
    >>> hide preacher
- else:
    >>> walk pins "Follow him"
    preacher: {oilman_short}! {oilman_short}, please! We're old friends!
    >>> hide preacher
    >>> shot high
    >>> sound thud "A heavy blow"
    >>> shake
    >>> wait 1
    >>> sound thud "Another"
    >>> sound pins "A pin rolls"
}
>>> stopsound
>>> music off
>>> wait 3
>>> shot normal
>>> walk end "Sit down"
>>> pose oilman sit
>>> wait 2
{has("diary_keep"): He finds that he has a book in his pocket. He doesn't open it.}
{has("last_look"): He is thinking about a boy turning round at a door.|He's trying to think of someone to tell.}
>>> cast butler door butler
>>> sound door "The stairs"
butler: Mr. {oilman_short}?
>>> blank
oilman: That's the lot.
>>> wait 1
>>> music triumph
>>> credits
-> END
