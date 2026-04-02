# Stardew Valley Mods
A collection of mods and content packs.

## [Helpful Spouses](#NotYetPublished)

( [source](HelpfulSpouses)
| [docs](HelpfulSpouses/README.md)
| [changelog](HelpfulSpouses/CHANGELOG.md) 
| [Inspired by LeFauxMatt](https://www.nexusmods.com/stardewvalley/mods/5175))

### Current Functionality
Currently, every day your spouse will do the following chore for you in the morning before you wake. There is no ability to prevent them from doing so.

#### Harvesting Crops
- Your spouse (or roommate) will harvest all of the crops on your farm or in your greenhouse.
- You have to speak to your spouse before the end of the day to claim these items, otherwise you will lose them.

#### Loving Animals
- Your spouse will love on each animal on the farm (excluding cat or dog).
- Your relationship will increase with each animal as if you were the one doing the petting.

### Roadmap
- Future Functionality
    - Interacting with machines to collect items.
    - Support for children to partake in chores.
- Balancing
    - Keeping the amount a spouse/child can do within the natural bounds of the game.
        - Could factor in relationship level.
        - Could provide a mod config flag to just do everything if people want a bypass.
- Stability
    - Currently, adding dialogue the way I currently am is not bueno and it will get lost in the void if you wait too long. I need to find a better way to get the information to the player (maybe Temporary Dialog)
    - Adding a cap to the different types of objects they can collect so it's impossible to overrun the gift inventory.
    - If you never pick up the items, is there another way to ensure that you can receive them on a subsequent day? (mail, etc)
    - If a spouse is for some reason unavailable on a certain day, they should not do any chores.
    - Make dialogue handling more robust by storing who the NPC is.
        - Handles edge cases of potentially changing spouses
    - If you don't talk to your spouse that day, maybe they can somehow alter the message?
- Dialogue
    - Optional configuration by talking to your spouse. (Or maybe by creating a chore list?)
    - Variety between characters.
    - Translation setup for if we want to add more language support.