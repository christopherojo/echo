# The owner's notes on the joined version (2026-12-25)

Word for word. Only the numbers were added; the [board](../issues/PLAYTEST-2.md) sorts them.

I am going to play through the joined version and point out things that I want updated. the order to complete these updates is up to you, but I'd focus on core gameplay first and making the game fun, then making the logic and progression of the game easy to understand, then art, then sound and music and whatever else I am forgetting. you can compare this to what makes dark souls or hobs or hades great, and which one you think is most impactful to bring our game up to a high level, well appreciated game like theirs.

Maybe group them and/or prioritize them then start building them and possibly parallelize some work

* **N001** the art style for the opening, I'd rework the opening comic with characters and pictures you create that better align with the story. it looks like the king is a queen then a king and the sword is different and has a wing on it now for some reason?
   * **N002** I thought th ekign was assassinated, that should be made more apparent, also the reason the crown exploded, wasn't it because the assassin tried to put on the crown themselves?
   * **N003** its also not very clear that the king had to give up the tangled zone, maybe the king opens up a map then draws an X on the tangled zone as it progresses worse over time. maybe we need a time lapse of the tangled getting worse over time
   * **N004** we should see the sword, but the assassin shuold sneak away with the crown, then they should try it on and the crown explodes.
* **N005** The opening area is still the boring one that chatgpt originally created, and it isn't the dynamic one like our greenhorn, or old capital, or other levels. the art style is ugly
* **N006** The awakening
   * **N007** maybe we should have an animation of our main character waking up.
   * **N008** maybe it starts with windy sounds and hollow music and a very foggy stage in purple, then the fade slowly starts to fade away and collect and create us, the echo, then we stand up and we can start moving around
   * **N009** the echo animation in unity created by gemini is ugly and should be deleted as that should be explained by the story.
   * **N010** too many campfires.
   * **N011** the path is very tight
   * **N012** the tutorial is not in the right order ( i already mentioned how its a steep jump from triple attack to dodge to parry, and we miss out on heavy attack, heavy charge, jump heavy, jump light, dodge light, dodge heavy. or maybe some of these dodge and jump combos should only be unlocked in later stages?)
   * **N013** the animation of us being beaten by the assassin could be more dramatic where we have a couple swings and rolls and attacks, then we both stand back and charge and a flash of light then im impaled and i slowly fall on my knees and die, then the scene fades away, and the particles seem to linger even after the animation fades away.
   * **N014** The three bridges seem unnecessary as I don't think we had enough time to build them out, we could make a sub area here or this should just be deleted when we remodel the awakening terrain.
   * **N015** the bridge relic has a wall that you can just walk straight through. there is no collision on the wall
   * **N016** the yellow tents are still floating and theres a campfire above them
   * **N017** having the text at the bottom of the tutorial to explain the moves goes against our animation of the tutorial statement, and its also more confusing on what they mean. the bells exercise is odd
   * **N018** similarly to the bells, on first run through i ran right past breaking the ground wood panel and the instruction for that
   * **N019** on the second house on the  left, the bottom part of the hosue is blocked by the house below it
   * **N020** the ghost house has an invisible wall so you cant enter
   * **N021** the echo tutorial is also ugly and unclear
   * **N022** plus it doesn't explain the health packs and the echo recharge pack.
   * **N023** the heavy attack training placement is odd
   * **N024** the orchard is quiet animation kind of stinks, and wave 1 wave 2 shouldn't have to be stated outloud, it should just spawn and maybe make the music more tense at that time, then it can fade away as you compelte wave 2.
   * **N025** the animation for using echo and the dodge heavy is also weird, also maybe there should be some longer delay in my ability to move after a dodge heavy as right now i think that and the jump smash are the most op attacks i nthe game. maybe a dodge heavy has me jump and thrust then i wobble forward a bit, and jump heavy has me stab my sword into the ground then i have to pull it out of the ground quickly.
   * **N026** the unity animation gemini made right before the mill hare is also bad and the hill has no collision
   * **N027** the mill hare could be made harder, its ridiculously easy to just walk around and dodge stuff, maybe its second phase involves more jumps and kicks.
   * **N028** the crown piece looks like an entire crown
   * **N029** the animation for the crown piece pick up is ugly and doesn't fit the style of the rest of the game
   * **N030** more odd placements of the checkpoints.
* **N031** the whole UI style of the health bar has to be reworked, same with the level ups and the health pots and the current level.
   * **N032** the stage stats page and pause menu needs to be reworked in terms of art style
   * **N033** main menu also needs to be upgraded to match the spirit of the game a bit more
* **N034** the end of level stats page looks nice, and i hope it works for 2 players I didn't test it yet.
* **N035** for 2 players, I am thinking of experimenting with maybe in the setting spage you can have each player select their cloak colour or some other aura that will make it easier to distinguish between player 1 and player 2
* **N036** the comic style is cool, but the comic going from the first stage to teh second doesn't really communicate teh story much and needs to be reworked. I don't know who the girl is in the photo, or that we are moving to salt coast, or what the girl is doing in the last photo if I am someone who hasn't player the game before
* **N037** salt coast
   * **N038** the guards at the beginning dont need arrows to understand where they are going
   * **N039** there should be some echo guards fighting each other that block the path
   * **N040** it should be even harder to get across
   * **N041** maybe some echo guards are shooting arrows across. and you can roll under them or something.
   * **N042** golden hares don't fit the vibe here, it should be a different easter egg
   * **N043** i don't know if these guards fit the salt coast vibe, i think either echo guards or something else for that warm up at the beginning of the stage
   * **N044** the terrain can also be remodeled because it seems like i jump right into things instead of walking towards the stage and warminig up a bit.
   * **N045** 2 checkpoints back to back? they dont really fit here
   * **N046** maybe the checkpoint should all share something in common, but per stage the design is slightly different so that they fit in the stage and dont stand out like a campfire in an ocean stage.
   * **N047** the stage also feels quite cramped.
   * **N048** the stage should have a different puzzle for when 2 players are both here, for example both players need to time an echo properly
   * **N049** I don't like text at the bottom of the stage telling you exactly what to do, maybe by hitting the bell the door shakes a bit, and if you hit both bells or more bells in the case of 2 players or however you set it up, the door will shudder more if almost everything is hit, and it will open if everything is hit
   * **N050** the crates in the shield customs guard area can be broken but their invisible walls still remain there when they shouldn't
   * **N051** the boss should be able to recognize when a player is just standing in one player with a charged sword waiting to swing. it could throw its shield at them or some other slightly out of range attack for player s who just try to camp with their charged attack as the boss walks closer to them.
   * **N052** We need a good way to up this bosses difficulty for too player,
   * **N053** plus the idea of having yourself be a distraction and having the echo do the damage is a great concept and shouldn't only be used once in the game
   * **N054** we should have more ideas of what to use the echo for in boss fights that give a reason for the player to parry
   * **N055** this boss fight is kind of cramped and salt coast also needs half a terrain rework
   * **N056** the waves don't rises out of the ground properly, they rise vertically then flow horizontally which looks ugly, they can be done better. 
   * **N057** the waves that block you from skipping these crab fights should cover the whole area not just a sliver of waves that represents that looks like you can just jump voer it. these waves can just always be in that area from the start, and they only drain out after you defeat the crabs. the same goes for the blocking wave that yo usee on the mountain it could be a waterfall, but all of this is subject to the terrain remodel.
   * **N058** the salt coast boss looks ugly and can use a character modelling upgrade
   * **N059** also they are just standing there waiting for you which i hate. at least they should have an idle animation or the exit a double door in order to enter the arena when you arive. the boss fight stadium also seems small. I am also worried this boss may be too easy with 2 players.
   * **N060** the bell mechanic will likely need to change with 2 players as well. even if one palyer you can just hit then dash and hit and still stun her.
   * **N061** the defeated text appears at the same time teh crown text shows up so you can't read both
   * **N062** the crown text is ugly and needs a rework
   * **N063** the wave should not disappear instantly when both bells are rung, it should continue to roll until the edge of the stage
   * **N064** the exit door should lead to a dark exit that a player can slowly walk into and fade away into or a long path that the player can't see the end of then and it takes them to the next level as the run through.
* **N065** the comic pictures for the salt pans don't line up but i am already expecting a full comic picture rework to match the style and spirit of the game
* **N066** salt pans
   * **N067** enemies shouldn't accidentally walk off the edge
   * **N068** the moving swing shouldn't stop at any point, it should just keep rotating
   * **N069** the enemies in the center stage spawn too early
   * **N070** the bell, level, and 2 cogs on the salt pans currently require text. maybe have the stage shake and make the lever shine or the cogs have a loading bar that shows progress so we don't require text to explain what the player needs to do.
   * **N071** the checkpoints in this area are kind of useless, in most games checkpoints are supposed to represent a save state of the players data and upgrades, and when they die they get set back to that state, not just teleported to the last checkpoint they had. In our game if we die we should have a respawn menu and then we spawn at the checkpoint, maybe the damage screen shows up there again and we have a try again or main menu or other settings buttons. I don't know if I forgot to mention it but it'd be useful to have a page or something on the main GUI that shows what current upgrades each player has individually selected when you leveled up
   * **N072** the x/7 glass should show up by the orb you picked up not in the centre of the screen.
   * **N073** it'd be cool if when you collect all the easter eggs / orbs for a level you get a little star on the map for that level. when you collect the last one for that level it should play a sound and (i cant htink of something exact right now but) show something small to show that you colelcted them all
   * **N074** the echo should also make waves for the mirror ray boss fight
* **N075** greenhorn
   * **N076** same thing with comics here, a bit confused to say what im supposed to be learning from that comic
   * **N077** some of the bridges don't have collision on the walls when they overlap with the path
   * **N078** it'd be more clear if the axes guy is just cutting wood already before you get close to him so you can tell he cuts wood
   * **N079** also strugglign to see how this would be difficult with 2 players
   * **N080** the vines holding the lift should struggle if you stand on the lift too soon
   * **N081** there is some terrain in the middle of the lift that prevents you from standing in teh center of it before it rises
   * **N082** i like the idea that you just have to jump across the moving bridges rather than there be a lever that freezes them in place.
   * **N083** again i think there should be some subtle indicators that the axe guy needs to cut the tree rather than just having large text plastered across the screen
   * **N084** I also think greenhorne should have its own collectibles like the glass orbs in salt pan, I think this colelctible thing should go for all stages and replace the golden hares stat at the end of each stage
   * **N085** maybe some collectibles can be hidden in a box? or they are in houses? or they are behind a tree? or you have to lead the axe guy to cut something else? or they are if you jump up the river? just some ideas
   * **N086** for belphry stag, you dont need text to say it runs where its head points. its pretty self explanatory
   * **N087** the last pole it hits tends to keep wiggling after the boss dies
   * **N088** the crown text and boss text overlap again
   * **N089** its hard to see the piece spawn in afte rthe boss dies if it even did, idk i couldnt tell
   * **N090** i like a longer path way after the game ends it seem we just run into a wall and are sent to the loading screen of the next stage.
* **N091** on a side note the loading screens you have made have been fantastic
   * **N092** it may be slightly better if we had the stage transitions like a greenhorn grass to the mountain area instead of just mountain (minor complaint)
* **N093** the collectibles for the stage end wrap up screen should show how much of you got out of the total available.
* **N094** the comics for the mountain area still ahve me chasing an assassin which I feel like is the wrong point of the story, i shouldn't see an assassin i should be following the sense of the shards, maybe the crown points to the next location of the shard or something, the ocmics need to all be reworkd anyway
* **N095** mountain area
   * **N096** maybe the winches are frozen and they only melt after we kill the bad guys (again i don't wnat the text but i do want it to somehow be clear)
   * **N097** the gate opening animation can be improved a little bit (it seems sped up)
   * **N098** there is no animation to when defeating the guards in the yard causes the other doors to be unlocked / they still looked closed even though the camera pans over to them.
   * **N099** maybe when we enter the guards yard the doors slams behind us so we are forced to fit, and then when we defeat them all then the door in front cracks open a bit and the door behind is fully open again.
   * **N100** the entrance behind the door to teleport to the next level is finicky, maybe yo uneed to extend the path more and let it be a dark entrance into the building or a dark cave or a long pathway? Idk i had to run through the door assets then jump in the air in order to progress the stage
   * **N101** make it so that the player can jump off the edge of this mountainous region, the enemies should be smart enough to not walk off the edge and potentially even hit the palyer and cause the palyer to fall off
   * **N102** again the text is unnecessary, the player cna figure out on their own that teh wind blows them down and that staying with the wagon move it up hill
   * **N103** if this stage is still too easy with 2 players you can potentially have snowballs falling from the left side as the wagon is being pushed up the hill, or maybe if you leave the wagon for too long it starts rolling (slowly) back down the hill
   * **N104** for the ram boss fight, when i said rocks falling down, i mean boulders, and they could fall randomly across the stage, they shouldn't be falling in teh same perfect positions each time.
   * **N105** also im noticing that when you parry, your sword should maybe turn your cloak colour or purple or glean blue or somethign that makes it mroe clear that you are parrying
   * **N106** the exit for this mountain stage should have a deeper cave entrance and right now it is currently impossible to progress to the next level
   * **N107** the previous level's cave entrance and exit for the winch subarea could also use a graphics update as well
   * **N108** movement speed can also be an upgrade for the character, im sure you can also think of more ways for the character to level up their attributes
* **N109** kiln area
   * **N110** it said secret revealted but i didn't see any collectible, it probably shouldn't be a hare anyway in this lave place
   * **N111** if you are going to have the bottom thing have the channels stay up for longer, then the channels should be pretty short to begin with, like short enough that someone can't cross them without first turning that lever at the bottom left
   * **N112** again teh campfire checkpoint is odly placed and is ugly, if anything it should be placed right after you get passed the lava lake part if any checkpoint at all is even encessary for the level, ebcause it doesn't seem too hard right now.
   * **N113** the middle turn pipe thingie doesn't seem to provide any intuition that it will speed up the hoise or why thats good
   * **N114** the gear when it arrives in its place doesn't give any visual indication that you should go left to the hoist, unless i missed it
   * **N115** the hoist has an invisible wall just before you get to it
   * **N116** enemies should try not to fall off as they attack you on the hoist
   * **N117** when the kiln's bosses' armor shatters maybe that just makes it take a second to regrow the lost armor rather than just increasing our damage premanently, maybe it will finish its attack and try to regrow armor if you are far away or it walks away to regrow armor or something like that
   * **N118** when the kiln boss dies it hides the crown piece, maybe it should fall over the explode into the debris like the other bosses
      * **N119** maybe this goes for all animal bosses who we can't show them easily running away
   * **N120** exit for this boss area too is broken and same rules for exit applies in terms of path or cave
* **N121** fenlight
   * **N122** maybe the walkspeed with teh lamp should be increased a bit, especially in the boss fight area
   * **N123** the underwater area is great but a fire should also go out if its brought underwater
   * **N124** i am not sure whats happeneing but it seems like there are these ghost purple attacks in the fenlight boss heron, even when there is light on the ground.
   * **N125** the boss is still pretty visible when the lights are low, I think we should make it even more invisbile, and almost completely invisbile if all 4 lights are out, but we should also ahve a way or a limited amount of time until the lights turn back on.
   * **N126** also maybe you can parry the wings gliding so you can stop the lights turning off, but this may make the game unbalanced.
   * **N127** the heron should also explode into debris after it does its death animation
   * **N128** the exit for the heron could be improved as well to get a proper cave exit or path exit
* **N129** im not sure maybe you could brainstorm a couple more stats for the stage end screen, or maybe it could also show who got the last hit on the boss, or what level you are, or your upgrades, or who died the most, or who picked up the crown
* **N130** the lost valley
   * **N131** this goes for all stages, but the ghost attacks for all the stages aren't necessary
      * **N132** the player will learn what attacks look like and wind ups by playing th egame, not seeing the attacks and a ghost version every time
   * **N133** in the lost valley, I think that the area could use more mobs as the current ones attack pretty slow and are sparse, but I haven't player the 2 player difficulty yet, also maybe
   * **N134** in the 2 hounds boss battle, the dogs are very small and its a bit hard to see when I can attack them vs when I can't, also they seem to just do a lot of running around, but in general they didn't seem to attack 2 much so it seemed pretty easy to beat if i was in 2 players
   * **N135** the exit was also finnicky in this area
   * **N136** and i killed the boss to quickly that i didn't get the see the dog revive the other dog
   * **N137** this boss fight could use inspiration from dark souls dogs boss fight or other  games for more attacks and stuff
   * **N138** i also lost track of how many stages should have collectibles in theme
* **N139** the old capital
   * **N140** by walking straight you fall off into a part of the terrain thats out of the main area but it doesn't kill you
   * **N141** maybe you should have the roots pulsing, or some other indication that hsows they are meant to be attacked.
   * **N142** im not sure what the echo guy is doing, but it seems like hes just walkign backwards as I try and dodge to catch up and attack him
   * **N143** i am not sure what I am suppsoed to do for the old capital final, I hit the root things, and that mechanism im not too sure how it works either but i managed to break the roots, then i beat the echo person, then its extremely unclear what to do next
   * **N144** and im not sure if its a bug or not but when i walk into the middle i go invisible for a second?
   * **N145** i think i figured out you are supposed to hit a pillar, but its unclear which pillar and its also difficult to exit the water reflcetion area once i jumped in, i was thinking maybe a jump ground attack could take you back out? or if you have other ideas?
   * **N146** was very confusing and asked gemini for help. I think there are just poor indicators for what you are supposed to do and whether its intentional or not that you flip to the other side of the water
   * **N147** also hte guards are easy to attack so far, might need to increase difficult and variety of attacks in 2 player mode
   * **N148** theres a backwards running animation as you walk towards old capital after you sovle that puzzle, idk if thats inrentional, also the hood on that running animation looks much better than the original us vs assasin fight that chatgpt built
   * **N149** the final boss has no health bar, and he just did 5000 damage in one hit somehow? ohh i figured it out, lowkey a cool mechance but maybe it hsould show that its drawing life force from you or something.
   * **N150** when the boss died it was hard to tell if hes dead or jsut bending down, hes supposed to be an echo of the king remembered wrong so hes evil right? or am i forgetting the story/
   * **N151** maybe there should be a cutscene or another comic before the final boss battle to show that he was remembered wrong
* **N152** I think it should explain the ending more like how the kingdom is now bound to remember parts of itself, or if you select the other ending it should show more about why the kingdom slowly changes and grows into a natural planet and why the echos and network stop.
* **N153** also maybe after you go past the final stage wrap up you can see the total stats for the whole run and who won in terms of damage and all that kind of stuff
* **N154** then you should have a short credits screen before going back to the main menu
