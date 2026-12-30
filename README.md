# Bottleneck

Choose up to seven items and see what really holds them back. Press `Ctrl+Shift+N` in a game, add items with **Add an item** or the **+** slot (click a chosen icon to remove it), and the mod follows their production chains over all your planets: it looks at the machines that make each item, takes every input they are waiting for, looks at the machines that make those, and so on until it reaches the links that limit the rest. The box at the top names them, the most important first, with the number of machines waiting for each. With several items chosen, a shared bottleneck is listed once, together with the chosen items it holds up.

Possible answers:

- **Too few machines**: they run at full speed and still make less than is needed.
- **It does not arrive**: enough is made, but machines elsewhere wait for it. Stations, vessels, belts or sorters are the problem.
- **Power**: most machines of that link run on a network that meets less than 90% of its demand, or have no power at all.
- **Mining or collecting** is at its limit, or runs slower than it could.
- **Nothing makes it**, or the chain waits for one of its own products and needs some put in by hand to start.
- **No bottleneck**: the item is made in sufficient amounts, or it piles up in its machines because nothing takes more.

Each link of the chain shows which item it is for (after the arrow), how much was made in the last minute, how much all its consumers would need at full speed, how many machines run, what the others wait for and on which planets they stand. The bottlenecks are orange and numbered as in the box. Click a link's icon to add that item to the chosen ones, and **Read again** for a fresh reading.

The needed amounts are the game's own reference rates, the same as in the statistics window. The window has English, Chinese and Turkish texts (EN / 中文 / TR buttons). The hotkey is in `BepInEx/config/bug.dsp.bottleneck.cfg`. The mod only reads the game; it changes nothing in your save.

## Limits

- The reading is a picture of the moment. In a factory that has just been started or changed, wait a minute and read again.
- An input that fewer than one in twenty machines wait for is not followed, unless it is the only one. The chain shows up to 30 items, and 10 more for each further chosen item.
- Items from miners, pumps, collectors, fractionators, ray receivers and the star assemblies of More Mega Structure end the chain; the mod does not look at those buildings one by one.
- In a multiplayer game, a client only sees the planets its game has loaded.

## Building from source

You need a current .NET SDK and the .NET Framework 4.7.2 targeting pack. The game, Unity and BepInEx assemblies are referenced from your own installation and are not part of this repository.

```text
dotnet build -c Release "-p:DSPGamePath=D:\Games\Dyson Sphere Program" "-p:BepInExCorePath=C:\path\to\BepInEx\core"
```

The output is `bin/Release/net472/BUG_Bottleneck.dll`. Copy it to `BepInEx/plugins/BUG_Bottleneck/`.

## License

MIT, see [LICENSE](LICENSE).
