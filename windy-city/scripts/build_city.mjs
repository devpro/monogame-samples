// Downloads the center of Chicago from OpenStreetMap, and writes what the game draws, in meters.
// The result is in git, so this script only runs again to refresh the city:
//   node windy-city/scripts/build_city.mjs [cache folder]
// The servers are often busy: with a cache folder, a second run only asks for what is missing.

import fs from 'node:fs';
import path from 'node:path';

const cache = process.argv[2];
const target = path.join(import.meta.dirname, '../src/WindyCity/Assets/City/chicago.json');
const servers = ['https://overpass-api.de/api/interpreter', 'https://overpass.private.coffee/api/interpreter'];

// is the corner of State Street and Madison Street, from which the addresses of the city are counted, moved to the middle of the Loop
const origin = { lat: 41.879, lon: -87.627 };
const meters = 111320;
const box = { south: 41.866, west: -87.642, north: 41.8925, east: -87.608 };
const near = `${box.south},${box.west},${box.north},${box.east}`;
// shows the towers around the center too, which make the skyline
const far = '41.8500,-87.6550,41.9060,-87.6080';

const queries = {
  buildings: `(way["building"](${near});relation["building"](${near}););`,
  parts: `way["building:part"](${near});`,
  skyline: `(way["building"]["building:levels"~"^([2-9][0-9]|1[0-9][0-9])$"](${far});way["building"]["height"~"^([7-9][0-9]|[1-4][0-9][0-9])"](${far}););`,
  streets: `way["highway"~"motorway|trunk|primary|secondary|tertiary|residential|unclassified"](${near});`,
  rails: `way["railway"="subway"]["bridge"](${near});`,
  water: `(way["natural"="water"](${near});relation["natural"="water"](${near}););`,
  parks: `way["leisure"~"park|garden"](${near});`,
  bigParks: `relation["leisure"="park"](${near});`
};

async function ask(server, query) {
  const response = await fetch(server, {
    method: 'POST',
    headers: { 'User-Agent': 'monogame-samples', 'Content-Type': 'application/x-www-form-urlencoded' },
    body: `data=${encodeURIComponent(`[out:json][timeout:20];${query}out geom;`)}`,
    signal: AbortSignal.timeout(25000)
  });
  if (!response.ok) {
    throw new Error(`${server} answers ${response.status}`);
  }
  return (await response.json()).elements;
}

// Gives one query at a time to each server, so that none gets more than its share.
async function downloadAll() {
  const found = {};
  const waiting = Object.entries(queries).map(([name, query]) => ({ name, query, tries: {} }));
  await Promise.all(servers.map(async server => {
    // counts the tries of each server alone, so that one that is down does not use up those of the other
    while (waiting.length > 0) {
      const task = waiting.find(one => !one.refused?.includes(server) && !one.isAsked);
      if (!task) {
        if (waiting.every(one => one.refused?.includes(server))) {
          return;
        }
        await new Promise(resolve => setTimeout(resolve, 500));
        continue;
      }
      task.isAsked = true;
      const file = cache && path.join(cache, `${task.name}.json`);
      if (file && fs.existsSync(file)) {
        found[task.name] = JSON.parse(fs.readFileSync(file));
        waiting.splice(waiting.indexOf(task), 1);
        continue;
      }
      try {
        found[task.name] = await ask(server, task.query);
        waiting.splice(waiting.indexOf(task), 1);
        console.log(task.name, found[task.name].length);
        if (file) {
          fs.writeFileSync(file, JSON.stringify(found[task.name]));
        }
      } catch (error) {
        console.log(task.name, error.message);
        task.isAsked = false;
        task.tries[server] = (task.tries[server] ?? 0) + 1;
        if (task.tries[server] === 3) {
          (task.refused ??= []).push(server);
        }
        await new Promise(resolve => setTimeout(resolve, 2000));
      }
    }
  }));
  // goes on without the towers far away, because the race never comes close to them
  if (!found.skyline) {
    console.warn('No answer for the skyline: the city stops at the borders of the map');
    found.skyline = [];
  }
  const missing = Object.keys(queries).filter(name => !found[name]);
  if (missing.length > 0) {
    throw new Error(`No answer for: ${missing.join(', ')}`);
  }
  return found;
}

const round = value => Math.round(value * 10) / 10;

function toMeters({ lat, lon }) {
  return [round((lon - origin.lon) * meters * Math.cos(origin.lat * Math.PI / 180)), round((origin.lat - lat) * meters)];
}

// Joins the ways of a relation, which each hold a piece of the outline.
function joinRings(members) {
  const pieces = members.filter(member => member.type === 'way' && member.geometry).map(member => member.geometry.map(toMeters));
  const rings = [];
  const isSame = (a, b) => a[0] === b[0] && a[1] === b[1];
  while (pieces.length > 0) {
    const ring = pieces.shift();
    for (let i = 0; i < pieces.length && !isSame(ring[0], ring.at(-1)); i++) {
      const piece = pieces[i];
      if (isSame(piece[0], ring.at(-1)) || isSame(piece.at(-1), ring.at(-1))) {
        ring.push(...(isSame(piece[0], ring.at(-1)) ? piece : piece.reverse()).slice(1));
        pieces.splice(i, 1);
        i = -1;
      }
    }
    rings.push(ring);
  }
  return rings;
}

// Cuts a ring along the borders of the map, because the lake goes on for 500 kilometers.
function clip(ring, [left, top, right, bottom]) {
  const sides = [[0, left, 1], [0, right, -1], [1, top, 1], [1, bottom, -1]];
  return sides.reduce((points, [axis, limit, sign]) => points.flatMap((point, i) => {
    const last = points.at(i - 1);
    const isInside = (point[axis] - limit) * sign >= 0;
    const wasInside = (last[axis] - limit) * sign >= 0;
    const share = (limit - last[axis]) / (point[axis] - last[axis]);
    const border = [round(last[0] + (point[0] - last[0]) * share), round(last[1] + (point[1] - last[1]) * share)];
    return isInside === wasInside ? (isInside ? [point] : []) : isInside ? [border, point] : [border];
  }), ring);
}

function open(ring) {
  return ring.length > 1 && ring[0][0] === ring.at(-1)[0] && ring[0][1] === ring.at(-1)[1] ? ring.slice(0, -1) : ring;
}

function getArea(ring) {
  return ring.reduce((sum, point, i) => sum + ring.at(i - 1)[0] * point[1] - point[0] * ring.at(i - 1)[1], 0) / 2;
}

function getCenter(ring) {
  return [0, 1].map(axis => ring.reduce((sum, point) => sum + point[axis], 0) / ring.length);
}

function isInside([x, z], ring) {
  return ring.reduce((inside, [ax, az], i) => {
    const [bx, bz] = ring.at(i - 1);
    return (az > z) !== (bz > z) && x < (bx - ax) * (z - az) / (bz - az) + ax ? !inside : inside;
  }, false);
}

function readHeight(tags, area) {
  const height = parseFloat(tags.height);
  const levels = parseFloat(tags['building:levels']);
  // guesses a height from the size when the map has none, as low houses are small
  return height || (levels ? levels * 3.7 + 2 : area < 150 ? 7 : area < 600 ? 14 : 22);
}

function toBuilding(element, ring) {
  const tags = element.tags;
  const outline = open(ring);
  const layer = parseFloat(tags.layer) || 0;
  if (tags.name === 'CTA Tower 12' || (layer >= 1 && (tags.shelter_type || tags.building === 'train_station')) || (layer >= 2 && tags.building === 'yes')) {
    // stands on the elevated tracks above the street, which the map only tells with a layer
    return { name: tags.name, height: 10.4, base: 6.6, ring: outline.flat() };
  }
  if (tags.building === 'roof') {
    // is only a roof on its posts, under which the street goes on
    const top = parseFloat(tags.height) || 6 + layer * 4;
    return { name: tags.name, height: top, base: top - 0.6, color: tags['building:colour'], ring: outline.flat() };
  }
  return {
    name: tags.name,
    height: round(readHeight(tags, Math.abs(getArea(outline)))),
    base: round(parseFloat(tags.min_height) || (parseFloat(tags['building:min_level']) || 0) * 3.7) || undefined,
    color: tags['building:colour'],
    material: tags['building:material'],
    ring: outline.flat()
  };
}

const data = await downloadAll();

const [left, bottom] = toMeters({ lat: box.south, lon: box.west });
const [right, top] = toMeters({ lat: box.north, lon: box.east });
const borders = [left - 1200, top - 1600, right + 2500, bottom + 1200];
const getRings = element => element.type === 'way' ? [element.geometry.map(toMeters)] : joinRings(element.members);

const parts = data.parts.map(element => toBuilding(element, element.geometry.map(toMeters)));
const seen = new Set();
const buildings = [...data.buildings, ...data.skyline].filter(element => !(parseFloat(element.tags.layer) < 0) && element.tags.highway !== 'elevator' && element.tags.name !== 'Food Trucks').filter(element => !seen.has(element.id) && seen.add(element.id)).flatMap(element => {
  const rings = element.type === 'way' ? getRings(element) : joinRings(element.members.filter(member => member.role !== 'inner'));
  return rings.filter(ring => ring.length > 3).flatMap(ring => {
    const building = toBuilding(element, ring);
    // leaves out the outline of a building that is drawn in parts, as the map asks, and gives its name to them
    const own = parts.filter(part => isInside(getCenter(pair(part.ring)), ring));
    own.forEach(part => {
      part.name ??= building.name;
      part.color ??= building.color;
      part.material ??= building.material;
    });
    const covered = own.reduce((sum, part) => sum + (part.base ? 0 : Math.abs(getArea(pair(part.ring)))), 0);
    return covered > 0.5 * Math.abs(getArea(open(ring))) ? [] : [building];
  });
});

function pair(numbers) {
  return Array.from({ length: numbers.length / 2 }, (_, i) => [numbers[i * 2], numbers[i * 2 + 1]]);
}

const isGround = tags => !tags.tunnel && !(parseFloat(tags.layer) < 0) && !tags.covered;
const result = {
  credit: '© OpenStreetMap contributors, ODbL 1.0, https://www.openstreetmap.org/copyright',
  buildings: [...buildings, ...parts],
  streets: data.streets.filter(way => isGround(way.tags)).map(way => ({
    name: way.tags.name,
    width: round((parseFloat(way.tags.lanes) || 2) * 3.4 + 1),
    bridge: way.tags.bridge ? true : undefined,
    // the points of a street with one way follow its cars
    oneWay: way.tags.oneway === 'yes' ? true : undefined,
    points: way.geometry.map(toMeters).flat()
  })),
  rails: data.rails.filter(way => parseFloat(way.tags.layer) >= 1).map(way => way.geometry.map(toMeters).flat()),
  water: data.water.flatMap(getRings).map(ring => open(clip(ring, borders)).flat()).filter(ring => ring.length > 6),
  parks: [...data.parks, ...data.bigParks].flatMap(getRings).map(ring => open(clip(ring, borders)).flat()).filter(ring => ring.length > 6)
};
fs.writeFileSync(target, JSON.stringify(result));
console.log(Object.entries(result).map(([name, list]) => `${name}: ${list.length}`).join(', '), `${fs.statSync(target).size >> 10} KB`);
