// Generates Assets/Resources/Data/levels.json: 100 levels, 5 worlds x 20.
const worlds = ["Modern City","Tropical Island","Snow Mountains","Neon City","Lost Kingdom"];
const objs = ["Distance","Coins","Time"];
const levels = [];
for (let id = 1; id <= 100; id++) {
  const world = Math.floor((id - 1) / 20), n = (id - 1) % 20, t = (id - 1) / 99;
  const objective = n % 5 === 4 ? "Time" : n % 3 === 2 ? "Coins" : "Distance";
  const base = +(12 + world * 1.2 + n * 0.15).toFixed(1);
  const target = objective === "Distance" ? 800 + id * 25 : objective === "Coins" ? 40 + id : 45 + Math.floor(id / 4) * 3;
  levels.push({
    id, world, name: `${worlds[world]} ${n + 1}`, objective, target,
    baseSpeed: base, maxSpeed: +(base + 8 + world * 1.5).toFixed(1),
    acceleration: +(0.10 + t * 0.12).toFixed(3),
    obstacleDensity: +(0.35 + t * 0.55).toFixed(2),
    coinDensity: +(0.7 - t * 0.25).toFixed(2),
    movingChance: +(world * 0.12 + n * 0.01).toFixed(2),
    starScores: (objective==="Distance"?[1,1.4,1.9]:objective==="Coins"?[8,12,18]:[14,20,28]).map(m=>Math.round(target*m))
  });
}
require("fs").writeFileSync("Assets/Resources/Data/levels.json", JSON.stringify({ levels }, null, 1));
console.log(levels.length, "levels");
