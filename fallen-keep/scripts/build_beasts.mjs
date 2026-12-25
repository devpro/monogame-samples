// Makes a light copy of a wolf or of a spider, with less than 60 bones and with the moves that the game asks for by name.
// The result is in git, so this script only runs again to change a move:
//   npm install --prefix <packages> @gltf-transform/core@4 @gltf-transform/extensions@4 @gltf-transform/functions@4 meshoptimizer three@0.180.0 sharp
//   node fallen-keep/scripts/build_beasts.mjs <packages> <original .glb> <wolf or spider>

import fs from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, source, kind] = process.argv.slice(2);
const require = createRequire(path.join(path.resolve(packages), 'package.json'));
const load = id => import(pathToFileURL(require.resolve(id)));
const { Document, NodeIO } = await load('@gltf-transform/core');
const { ALL_EXTENSIONS } = await load('@gltf-transform/extensions');
const { simplifyPrimitive, weldPrimitive } = await load('@gltf-transform/functions');
const { MeshoptSimplifier } = await load('meshoptimizer');
const { Matrix4, Quaternion, Vector3 } = await import(pathToFileURL(path.join(path.resolve(packages), 'node_modules/three/build/three.module.js')));
const sharp = require('sharp');
await MeshoptSimplifier.ready;

const FRAME = 1 / 30;
const MOST_JOINTS = 58;
const FUR_SHARE = 0.65;

const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const original = (await io.read(source)).getRoot();
const simplifyName = name => name.replace(/_0?\d{1,3}$/, '');
const nodes = original.listNodes();
const nodeOf = new Map(nodes.map(node => [simplifyName(node.getName()), node]));
const clips = new Map(original.listAnimations().map(animation => [animation.getName().split('|').pop(), readClip(animation)]));

function readClip(animation) {
  const channels = animation.listChannels().map(channel => {
    const sampler = channel.getSampler();
    return { node: channel.getTargetNode(), path: channel.getTargetPath(), times: sampler.getInput().getArray(), output: sampler.getOutput() };
  });
  return { channels, length: Math.max(...channels.map(channel => channel.times.at(-1))) };
}

/** Gives each bone its place against its parent, at one moment of a move of the file. */
function sample(name, time) {
  const pose = new Map(nodes.map(node => [node, {
    translation: new Vector3(...node.getTranslation()), rotation: new Quaternion(...node.getRotation()), scale: new Vector3(...node.getScale())
  }]));
  const { channels, length } = clips.get(name);
  const at = ((time % length) + length) % length;
  for (const { node, path: target, times, output } of channels) {
    if (target === 'weights') {
      continue;
    }
    let next = times.findIndex(value => value >= at);
    next = next < 0 ? times.length - 1 : next;
    const before = Math.max(0, next - 1);
    const share = next === before ? 0 : (at - times[before]) / (times[next] - times[before]);
    const [a, b] = [output.getElement(before, []), output.getElement(next, [])];
    pose.get(node)[target] = target === 'rotation' ? new Quaternion(...a).slerp(new Quaternion(...b), share) : new Vector3(...a).lerp(new Vector3(...b), share);
  }
  return { bones: pose, lift: new Matrix4() };
}

/** Mixes two poses, and the ways in which they are lifted from the ground. */
function mix(a, b, share) {
  const bones = new Map([...a.bones].map(([node, one]) => {
    const two = b.bones.get(node);
    return [node, { translation: one.translation.clone().lerp(two.translation, share), rotation: one.rotation.clone().slerp(two.rotation, share), scale: one.scale }];
  }));
  const [from, to] = [split(a.lift), split(b.lift)];
  return { bones, lift: new Matrix4().compose(from.position.lerp(to.position, share), from.rotation.slerp(to.rotation, share), new Vector3(1, 1, 1)) };
}

function split(matrix) {
  const [position, rotation, scale] = [new Vector3(), new Quaternion(), new Vector3()];
  matrix.decompose(position, rotation, scale);
  return { position, rotation };
}

const ease = value => { const share = Math.min(1, Math.max(0, value)); return share * share * (3 - 2 * share); };

/** Plays poses one after the other: each entry has a time and a pose. */
const chain = keys => time => {
  const next = keys.findIndex(([at]) => at >= time);
  if (next <= 0) {
    return next === 0 ? keys[0][1] : keys.at(-1)[1];
  }
  return mix(keys[next - 1][1], keys[next][1], ease((time - keys[next - 1][0]) / (keys[next][0] - keys[next - 1][0])));
};

/** Turns and moves the whole body, in meters of the game. */
function raise(pose, { up = 0, ahead = 0, pitch = 0, roll = 0, middle = 0 }) {
  const turn = new Matrix4().makeRotationX(pitch).multiply(new Matrix4().makeRotationZ(roll));
  const lift = new Matrix4().makeTranslation(0, middle + up, ahead).multiply(turn).multiply(new Matrix4().makeTranslation(0, -middle, 0));
  return { bones: pose.bones, lift: lift.multiply(pose.lift) };
}

/** Takes some bones from another pose. */
function borrow(pose, other, names) {
  const bones = new Map(pose.bones);
  names.forEach(name => bones.set(nodeOf.get(name), other.bones.get(nodeOf.get(name))));
  return { bones, lift: pose.lift };
}

/** Turns one bone around an axis of the game, whatever the axes of the file are. */
function bend(pose, name, axis, angle) {
  const node = nodeOf.get(name);
  const world = getWorlds(pose);
  const turn = new Quaternion().setFromAxisAngle(axis, angle);
  const own = split(world(node)).rotation;
  const parent = split(world(node.getParentNode())).rotation;
  const bones = new Map(pose.bones);
  bones.set(node, { ...pose.bones.get(node), rotation: parent.invert().multiply(turn).multiply(own) });
  return { bones, lift: pose.lift };
}

const beasts = {
  wolf: {
    file: 'Wolf/wolf.glb',
    length: 1.85,
    turn: 0,
    parts: { Wolf_Eye: ['Eyes', 0.12, 512], Wolf_Mouth: ['Mouth', 0.2, 1024], Wolf_Skin: ['Skin', 0.8, 2048], Wolf_Head: ['Head', 0.35, 2048], Wolf_Fur: ['Fur', 1, 2048] },
    getMoves: () => {
      const still = sample('01_Idle', 0);
      const snarl = sample('09_Snarl', 2);
      const jaws = ['jaw', 'lip_upper_L', 'lip_upper_R', 'snout_L', 'snout_R'];
      const open = sample('10_Bite', 0.72);
      const low = raise(snarl, { up: -0.10, pitch: 0.06 });
      const stretched = raise(borrow(sample('04_Gallop', 0.2), open, jaws), { up: 0.42, pitch: -0.18, middle: 0.6 });
      const falling = raise(borrow(sample('04_Gallop', 0.32), open, jaws), { up: 0.16, pitch: 0.20, middle: 0.6 });
      const flinch = raise(borrow(sample('09_Snarl', 1), open, jaws), { up: -0.12, ahead: -0.22, pitch: 0.12, middle: 0.5 });
      const lying = raise(mix(still, sample('04_Gallop', 0.36), 0.4), { up: -0.46, roll: 1.45, middle: 0.62 });
      return {
        Idle: loop('01_Idle'), Ready: loop('09_Snarl'), Walk: loop('02_Walk'), Jog: loop('03_Trot'), Sprint: loop('04_Gallop'),
        // cuts the long waits before and after the snap
        Bite: [0.9, time => sample('10_Bite', 0.15 + time * 1.45)],
        Pounce: [1.25, chain([[0, snarl], [0.28, low], [0.36, low], [0.55, stretched], [0.72, falling], [0.86, low], [1.25, snarl]])],
        Hurt: [0.55, chain([[0, snarl], [0.12, flinch], [0.55, snarl]])],
        Broken: [1.1, chain([[0, snarl], [0.16, flinch], [0.8, raise(flinch, { up: -0.03 })], [1.1, snarl]])],
        Death: [1.2, chain([[0, snarl], [0.22, flinch], [0.7, lying], [0.82, raise(lying, { up: 0.03 })], [1.0, lying], [1.2, lying]])]
      };
    },
    // is how fast the paws carry the body in the game, for the three ways to walk
    paces: { Walk: 1.5, Jog: 4.3, Sprint: 6.8 },
    feet: ['fingers_L', 'fingers_R', 'toes_L', 'toes_R']
  },
  spider: {
    file: 'Spider/spider.glb',
    length: 1.7,
    turn: Math.PI,
    parts: { Wolf_Spider_Material: ['Skin', 1, 1024] },
    getMoves: () => {
      const still = sample('Spider walking', 0.3);
      const across = new Vector3(1, 0, 0);
      const lift = (pose, angle, share = 1) => [['LegSegmentA.L.001', 1], ['LegSegmentA.R.001', 1], ['LegSegmentA.L.002', 0.45], ['LegSegmentA.R.002', 0.45], ['Fang.L', -0.5], ['Fang.R', -0.5]]
        .reduce((sum, [name, part]) => bend(sum, name, across, -angle * part * share), pose);
      const reared = raise(lift(still, 1.05), { up: 0.12, ahead: -0.10, pitch: -0.38 });
      const down = raise(lift(still, -0.12), { up: -0.02, ahead: 0.28, pitch: 0.16 });
      const flat = raise(still, { up: -0.10, ahead: -0.12 });
      const legs = ['L', 'R'].flatMap(side => ['001', '002', '003', '004'].map(number => [side, number]));
      const breathe = time => {
        const wave = Math.sin(time / 3 * Math.PI * 2);
        return bend(bend(bend(still, 'Back', across, wave * 0.05), 'PedopalpSegmentA.L', across, Math.sin(time * Math.PI * 4 / 3) * 0.10), 'PedopalpSegmentA.R', across, Math.cos(time * Math.PI * 4 / 3) * 0.10);
      };
      // curls the legs over the belly, as a dead spider does
      const curled = legs.reduce((sum, [side, number]) => {
        const way = new Vector3(0, 0, side === 'L' ? 1 : -1);
        const sign = getSide(sum, `LegSegmentA.${side}.${number}`);
        return bend(bend(sum, `LegSegmentB.${side}.${number}`, way.set(0, 0, 1), -sign * 0.5), `LegSegmentD.${side}.${number}`, way, -sign * 0.9);
      }, still);
      const back = raise(curled, { up: -0.16, roll: Math.PI * 0.97, middle: 0.34 });
      return {
        Idle: [3, breathe], Ready: [1.5, time => raise(lift(still, 0.35 + Math.sin(time / 1.5 * Math.PI * 2) * 0.06), { pitch: -0.10, up: 0.03 })],
        Walk: loop('Spider walking'), Jog: loop('Spider walking fast'), Sprint: loop('Spider running'),
        Bite: [0.9, chain([[0, still], [0.30, reared], [0.38, reared], [0.50, down], [0.62, down], [0.9, still]])],
        Pounce: [1.25, chain([[0, still], [0.28, flat], [0.38, flat], [0.55, raise(reared, { up: 0.45 })], [0.76, down], [0.90, flat], [1.25, still]])],
        Hurt: [0.55, chain([[0, still], [0.10, raise(flat, { pitch: -0.12, ahead: -0.1 })], [0.55, still]])],
        Broken: [1.1, chain([[0, still], [0.14, raise(flat, { pitch: -0.12, ahead: -0.1 })], [0.8, flat], [1.1, still]])],
        Death: [1.2, chain([[0, still], [0.15, raise(still, { up: 0.25, roll: 0.8 })], [0.45, back], [0.56, raise(back, { up: 0.05 })], [0.7, back], [1.2, back]])]
      };
    },
    paces: { Walk: 1.5, Jog: 4.3, Sprint: 6.8 },
    feet: ['L', 'R'].flatMap(side => ['001', '002', '003', '004'].map(number => `LegSegmentF.${side}.${number}`))
  }
};
const beast = beasts[kind];
const loop = name => [clips.get(name).length, time => sample(name, time), true];

const skin = original.listSkins()[0];
const joints = skin.listJoints();
const binds = joints.map((_, i) => new Matrix4().fromArray(skin.getInverseBindMatrices().getElement(i, [])));

/** Places the bones of a pose, in the space of the file. */
function getRawWorlds(pose) {
  const worlds = new Map();
  const place = node => {
    if (!worlds.has(node)) {
      const { translation, rotation, scale } = pose.bones.get(node);
      const local = new Matrix4().compose(translation, rotation, scale);
      const parent = node.getParentNode();
      worlds.set(node, parent ? place(parent).clone().multiply(local) : local);
    }
    return worlds.get(node);
  };
  return place;
}

const primitives = nodes.filter(node => node.getMesh()).flatMap(node => node.getMesh().listPrimitives());
const firstName = beast === beasts.wolf ? '01_Idle' : 'Spider walking';
const rest = sample(firstName, 0);
const base = getRawWorlds(rest)(joints[0]).clone().multiply(binds[0]);

// measures the body in its first pose, to give it the right size with its feet on the ground
const restMatrices = joints.map((joint, i) => getRawWorlds(rest)(joint).clone().multiply(binds[i]));
const bounds = { low: new Vector3(Infinity, Infinity, Infinity), high: new Vector3(-Infinity, -Infinity, -Infinity) };
for (const primitive of primitives.filter(item => item.getMaterial().getName() !== 'Wolf_Fur')) {
  const [position, joint, weight] = ['POSITION', 'JOINTS_0', 'WEIGHTS_0'].map(name => primitive.getAttribute(name));
  for (let i = 0; i < position.getCount(); i += 7) {
    const place = new Vector3(...position.getElement(i, []));
    const sum = new Vector3();
    joint.getElement(i, []).forEach((index, k) => sum.addScaledVector(place.clone().applyMatrix4(restMatrices[index]), weight.getElement(i, [])[k]));
    bounds.low.min(sum);
    bounds.high.max(sum);
  }
}
const size = beast.length / (bounds.high.z - bounds.low.z);
const middle = bounds.low.clone().add(bounds.high).multiplyScalar(0.5);
const toGame = new Matrix4().makeRotationY(beast.turn).multiply(new Matrix4().makeScale(size, size, size)).multiply(new Matrix4().makeTranslation(-middle.x, -bounds.low.y, -middle.z));

/** Places the bones of a pose, in meters of the game. */
function getWorlds(pose) {
  const raw = getRawWorlds(pose);
  return node => pose.lift.clone().multiply(toGame).multiply(raw(node));
}

function getSide(pose, name) {
  return Math.sign(split(getWorlds(pose)(nodeOf.get(name.replace('SegmentA', 'SegmentF')))).position.x - split(getWorlds(pose)(nodeOf.get(name))).position.x);
}

// follows a corner through a pose with the matrix of its bone
const unbase = toGame.clone().multiply(base).invert();
const restPlaces = binds.map(bind => { const { position, rotation } = split(toGame.clone().multiply(base).multiply(bind.clone().invert())); return new Matrix4().compose(position, rotation, new Vector3(1, 1, 1)); });
const getMoved = pose => { const world = getWorlds(pose); return joints.map((joint, i) => world(joint).clone().multiply(binds[i]).multiply(unbase)); };

const moves = Object.entries(beast.getMoves()).map(([name, [length, getPose, isLoop]]) => {
  const count = Math.max(2, Math.round(length / FRAME) + 1);
  const times = Array.from({ length: count }, (_, i) => i * length / (count - 1));
  return { name, times, frames: times.map(time => getMoved(getPose(isLoop && time === length ? 0 : time))) };
});

// gives each walk the pace that the game expects, so that no foot slides
for (const move of moves.filter(item => beast.paces[item.name])) {
  const speeds = beast.feet.flatMap(foot => {
    const index = joints.indexOf(nodeOf.get(foot));
    const places = move.frames.map(frame => new Vector3().setFromMatrixPosition(frame[index].clone().multiply(restPlaces[index])));
    const low = Math.min(...places.map(place => place.y));
    return places.slice(1).map((place, i) => ({ speed: (places[i].z - place.z) / (move.times[i + 1] - move.times[i]), isDown: place.y < low + 0.03 })).filter(item => item.isDown && item.speed > 0).map(item => item.speed);
  }).sort((a, b) => a - b);
  const own = speeds[Math.floor(speeds.length / 2)];
  // slows the legs that would be too quick for the eye, which so many legs hide
  const pace = Math.max(own / beast.paces[move.name], 0.28 / move.times.at(-1));
  move.times = move.times.map(time => time * pace);
  console.log(move.name, 'has', own.toFixed(2), 'm/s in its file, now lasts', move.times.at(-1).toFixed(2), 's');
}

// finds the bones that can go: those whose skin hardly leaves the place that their parent gives it
const loads = joints.map(() => ({ weight: 0, middle: new Vector3() }));
for (const primitive of primitives) {
  const [position, joint, weight] = ['POSITION', 'JOINTS_0', 'WEIGHTS_0'].map(name => primitive.getAttribute(name));
  const share = 1 / position.getCount();
  for (let i = 0; i < position.getCount(); i++) {
    const place = new Vector3(...position.getElement(i, [])).applyMatrix4(toGame.clone().multiply(base));
    const [index, amount] = [joint.getElement(i, []), weight.getElement(i, [])];
    index.forEach((bone, k) => { loads[bone].weight += amount[k] * share; loads[bone].middle.addScaledVector(place, amount[k] * share); });
  }
}
loads.forEach(load => load.weight > 0 && load.middle.divideScalar(load.weight));
const kept = new Set(joints.keys());
const getParent = index => { let parent = joints.indexOf(joints[index].getParentNode()); while (parent >= 0 && !kept.has(parent)) { parent = joints.indexOf(joints[parent].getParentNode()); } return parent; };
const someFrames = moves.flatMap(move => move.frames.filter((_, i) => i % 6 === 0));
const getCost = index => {
  const parent = getParent(index);
  if (parent < 0) {
    return Infinity;
  }
  const { weight, middle: place } = loads[index];
  // counts what already hangs on this bone too, because it would follow
  return weight === 0 ? 0 : (0.0002 + weight) * someFrames.reduce((sum, frame) => sum + place.clone().applyMatrix4(frame[index]).distanceTo(place.clone().applyMatrix4(frame[parent])), 0) / someFrames.length;
};
while (kept.size > MOST_JOINTS) {
  const worst = [...kept].map(index => [getCost(index), index]).sort((a, b) => a[0] - b[0])[0][1];
  const parent = getParent(worst);
  const [a, b] = [loads[worst], loads[parent]];
  if (a.weight > 0) {
    b.middle.multiplyScalar(b.weight).addScaledVector(a.middle, a.weight).divideScalar(a.weight + b.weight);
    b.weight += a.weight;
  }
  kept.delete(worst);
}
const order = [...kept];
const newIndex = joints.map((_, i) => order.indexOf(kept.has(i) ? i : getParent(i)));
console.log('keeps', order.length, 'bones of', joints.length, ':', order.map(i => simplifyName(joints[i].getName())).join(' '));

const result = new Document();
const buffer = result.createBuffer();
const store = (type, array) => result.createAccessor().setType(type).setArray(array).setBuffer(buffer);
const floats = (type, values) => store(type, new Float32Array(values));
const scene = result.createScene();
const parents = order.map(index => order.indexOf(getParent(index)));
const toLocals = worlds => worlds.map((world, i) => split(parents[i] < 0 ? world : worlds[parents[i]].clone().invert().multiply(world)));
const restLocals = toLocals(order.map(index => restPlaces[index]));
const bones = order.map((index, i) => result.createNode(simplifyName(joints[index].getName())).setTranslation(restLocals[i].position.toArray()).setRotation(restLocals[i].rotation.toArray()));
bones.forEach((bone, i) => (parents[i] < 0 ? scene : bones[parents[i]]).addChild(bone));
const newSkin = result.createSkin().setInverseBindMatrices(floats('MAT4', order.flatMap(index => restPlaces[index].clone().invert().toArray())));
bones.forEach(bone => newSkin.addJoint(bone));

/** Puts the color of each tuft into its image, because the game reads no color from a corner. */
async function dyeFur(parts, texture, imageSize) {
  const CELLS = 8;
  const cards = parts.flatMap(primitive => {
    const [color, uv, indices] = [primitive.getAttribute('COLOR_0'), primitive.getAttribute('TEXCOORD_0'), primitive.getIndices().getArray()];
    const links = Uint32Array.from({ length: uv.getCount() }, (_, i) => i);
    const find = i => { while (links[i] !== i) { i = links[i] = links[links[i]]; } return i; };
    for (let i = 0; i < indices.length; i += 3) {
      links[find(indices[i])] = find(indices[i + 1]);
      links[find(indices[i])] = find(indices[i + 2]);
    }
    const groups = new Map();
    links.forEach((_, i) => { const key = find(i); groups.set(key, [...(groups.get(key) ?? []), i]); });
    const triangles = new Map();
    for (let i = 0; i < indices.length; i += 3) {
      const key = find(indices[i]);
      triangles.set(key, [...(triangles.get(key) ?? []), indices[i], indices[i + 1], indices[i + 2]]);
    }
    return [...groups].filter(([key]) => triangles.has(key)).map(([key, corners]) => {
      const uvs = corners.map(corner => uv.getElement(corner, []));
      const cell = [0, 1].map(k => Math.min(CELLS - 1, Math.floor(uvs.reduce((sum, value) => sum + value[k], 0) / uvs.length * CELLS)));
      const ends = [0, 1].map(isTip => {
        const chosen = corners.filter((_, i) => (uvs[i][1] * CELLS - cell[1] < 0.5) === Boolean(isTip));
        const from = chosen.length > 0 ? chosen : corners;
        return [0, 1, 2].map(k => from.reduce((sum, corner) => sum + color.getElement(corner, [])[k], 0) / from.length);
      });
      return { primitive, corners, uvs, cell, look: ends.flat(), triangles: triangles.get(key) };
    });
  });
  // leaves the short coat of the head and of the legs to their skin, where a tuft looks like a tile
  const isShort = ({ primitive, corners }) => {
    const [index, weight] = ['JOINTS_0', 'WEIGHTS_0'].map(name => primitive.getAttribute(name).getElement(corners[0], []));
    return /^(head|jaw|lip|cheek|ear|brow|snout|forearm|hand|finger|carpus|shin|foot|toes|hock)/.test(simplifyName(joints[index[weight.indexOf(Math.max(...weight))]].getName()));
  };
  // leaves out some of the others evenly, because the skin under them has the same colors
  const chosen = cards.filter((card, i) => (i * 0.618034) % 1 < FUR_SHARE && !isShort(card));
  const distance = (a, b) => a.reduce((sum, value, i) => sum + (value - b[i]) ** 2, 0);
  let looks = Array.from({ length: CELLS * CELLS }, (_, i) => chosen[Math.floor((i + 0.5) * chosen.length / CELLS / CELLS)].look);
  for (let round = 0; round < 12; round++) {
    const sums = looks.map(() => ({ count: 0, look: [0, 0, 0, 0, 0, 0] }));
    for (const card of chosen) {
      card.group = looks.reduce((best, look, i) => distance(card.look, look) < distance(card.look, looks[best]) ? i : best, 0);
      sums[card.group].count++;
      card.look.forEach((value, i) => { sums[card.group].look[i] += value; });
    }
    looks = looks.map((look, i) => sums[i].count > 0 ? sums[i].look.map(value => value / sums[i].count) : look);
  }
  const step = imageSize / CELLS;
  const pixels = await sharp(texture.getImage()).resize(imageSize, imageSize).ensureAlpha().raw().toBuffer();
  const dyed = Buffer.alloc(pixels.length);
  const toScreen = value => value <= 0.0031308 ? value * 12.92 : 1.055 * value ** (1 / 2.4) - 0.055;
  looks.forEach((look, group) => {
    const counts = new Map();
    chosen.filter(card => card.group === group).forEach(card => { const key = card.cell.join(); counts.set(key, (counts.get(key) ?? 0) + 1); });
    const [column, row] = ([...counts].sort((a, b) => b[1] - a[1])[0]?.[0] ?? '0,0').split(',').map(Number);
    for (let y = 0; y < step; y++) {
      const tip = 1 - y / (step - 1);
      for (let x = 0; x < step; x++) {
        const from = ((row * step + y) * imageSize + column * step + x) * 4;
        const to = ((Math.floor(group / CELLS) * step + y) * imageSize + (group % CELLS) * step + x) * 4;
        for (let k = 0; k < 3; k++) {
          const tone = look[k] * (1 - tip) + look[k + 3] * tip;
          dyed[to + k] = Math.min(255, Math.max(pixels[from + 3] > 8 ? pixels[from + k] : 190, 60) * toScreen(Math.min(1, tone)));
        }
        dyed[to + 3] = pixels[from + 3];
      }
    }
  });
  const image = await sharp(dyed, { raw: { width: imageSize, height: imageSize, channels: 4 } }).png({ compressionLevel: 9 }).toBuffer();
  // splits the tufts, because one part holds 65536 corners at the most
  const groups = [[]];
  let count = 0;
  for (const card of chosen) {
    if (count + card.corners.length > 65000) {
      groups.push([]);
      count = 0;
    }
    groups.at(-1).push(card);
    count += card.corners.length;
  }
  console.log('keeps', chosen.length, 'tufts of', cards.length);
  return { image, groups: groups.map(group => {
    const data = { POSITION: [], NORMAL: [], TEXCOORD_0: [], JOINTS_0: [], WEIGHTS_0: [], indices: [] };
    for (const { primitive, corners, uvs, cell, group: look, triangles } of group) {
      const start = data.POSITION.length;
      const local = new Map(corners.map((corner, i) => [corner, start + i]));
      corners.forEach((corner, i) => {
        for (const name of ['POSITION', 'NORMAL', 'JOINTS_0', 'WEIGHTS_0']) {
          data[name].push(primitive.getAttribute(name).getElement(corner, []));
        }
        data.TEXCOORD_0.push([0, 1].map(k => ([look % CELLS, Math.floor(look / CELLS)][k] + Math.min(0.99, Math.max(0.01, uvs[i][k] * CELLS - cell[k]))) / CELLS));
      });
      data.indices.push(...triangles.map(corner => local.get(corner)));
    }
    return data;
  }) };
}

const textures = new Map();
async function copyTexture(texture, size, isSurface) {
  if (!texture) {
    return null;
  }
  if (!textures.has(texture)) {
    let image = sharp(texture.getImage()).removeAlpha().resize(size, size, { fit: 'inside', withoutEnlargement: true });
    if (isSurface) {
      // fills the red, which the game reads as the light that reaches a corner, and leaves no metal on an animal
      image = image.linear([0, 1, 0], [255, 0, 0]);
    }
    textures.set(texture, result.createTexture().setMimeType('image/jpeg').setImage(await image.jpeg({ quality: 88, chromaSubsampling: '4:4:4', mozjpeg: true }).toBuffer()));
  }
  return textures.get(texture);
}

let triangles = 0;
function addPart(name, material, data, share) {
  const place = toGame.clone().multiply(base);
  const weights = data.JOINTS_0.map((index, i) => {
    const sums = new Map();
    index.forEach((bone, k) => sums.set(newIndex[bone], (sums.get(newIndex[bone]) ?? 0) + data.WEIGHTS_0[i][k]));
    const list = [...sums].filter(([, value]) => value > 0);
    const total = list.reduce((sum, [, value]) => sum + value, 0) || 1;
    return Array.from({ length: 4 }, (_, k) => list[k] ? [list[k][0], list[k][1] / total] : [0, 0]);
  });
  const primitive = result.createPrimitive().setMaterial(material)
    .setAttribute('POSITION', floats('VEC3', data.POSITION.flatMap(value => new Vector3(...value).applyMatrix4(place).toArray())))
    .setAttribute('NORMAL', floats('VEC3', data.NORMAL.flatMap(value => new Vector3(...value).transformDirection(place).toArray())))
    .setAttribute('TEXCOORD_0', floats('VEC2', data.TEXCOORD_0.flat()))
    .setAttribute('JOINTS_0', store('VEC4', new Uint8Array(weights.flat().map(([bone]) => bone))))
    .setAttribute('WEIGHTS_0', floats('VEC4', weights.flat().map(([, value]) => value)))
    .setIndices(store('SCALAR', new Uint32Array(data.indices)));
  if (share < 1) {
    weldPrimitive(primitive);
    simplifyPrimitive(primitive, { simplifier: MeshoptSimplifier, ratio: share, error: 0.002 });
  }
  const indices = primitive.getIndices();
  indices.setArray(new Uint16Array(indices.getArray()));
  triangles += indices.getCount() / 3;
  console.log(name, indices.getCount() / 3, 'triangles');
  scene.addChild(result.createNode(name).setMesh(result.createMesh(name).addPrimitive(primitive)).setSkin(newSkin));
}

for (const [oldName, [name, share, imageSize]] of Object.entries(beast.parts)) {
  const parts = primitives.filter(primitive => primitive.getMaterial().getName() === oldName);
  const old = parts[0].getMaterial();
  const material = result.createMaterial(name).setMetallicFactor(0).setRoughnessFactor(old.getRoughnessFactor());
  if (name === 'Fur') {
    const { image, groups } = await dyeFur(parts, old.getBaseColorTexture(), imageSize);
    material.setBaseColorTexture(result.createTexture().setMimeType('image/png').setImage(image)).setAlphaMode('MASK');
    groups.forEach((group, i) => addPart(`Fur${i}`, material, group, 1));
    continue;
  }
  material.setBaseColorTexture(await copyTexture(old.getBaseColorTexture(), imageSize, false)).setNormalTexture(await copyTexture(old.getNormalTexture(), imageSize, false))
    .setMetallicRoughnessTexture(await copyTexture(old.getMetallicRoughnessTexture(), imageSize / 2, true));
  parts.forEach((primitive, i) => {
    const read = semantic => Array.from({ length: primitive.getAttribute(semantic).getCount() }, (_, k) => primitive.getAttribute(semantic).getElement(k, []));
    const data = Object.fromEntries(['POSITION', 'NORMAL', 'TEXCOORD_0', 'JOINTS_0', 'WEIGHTS_0'].map(semantic => [semantic, read(semantic)]));
    addPart(`${name}${i}`, material, { ...data, indices: Array.from(primitive.getIndices().getArray()) }, share);
  });
}

const tracks = new Map();
for (const { name, times, frames } of moves) {
  const input = floats('SCALAR', times);
  const locals = frames.map(frame => toLocals(order.map(index => frame[index].clone().multiply(restPlaces[index]))));
  tracks.set(name, bones.flatMap((bone, i) => [['translation', 'position', 'VEC3'], ['rotation', 'rotation', 'VEC4']].flatMap(([target, key, type]) => {
    const values = locals.map(frame => frame[i][key].toArray());
    if (type === 'VEC4') {
      // keeps the short way between two turns
      values.forEach((value, k) => { if (k > 0 && value.reduce((sum, number, n) => sum + number * values[k - 1][n], 0) < 0) { values[k] = value.map(number => -number); } });
    }
    return values.some(value => value.some((number, k) => Math.abs(number - restLocals[i][key].toArray()[k]) > 1e-4))
      ? [{ bone, target, input, output: floats(type, values.flat()) }] : [];
  })));
}
// gives a beast the names of the moves with and without a sword in the hand, because the rules ask for both
const aliases = { WalkCalm: 'Walk', Run: 'Jog', SprintCalm: 'Sprint' };
for (const [name, from] of [...tracks.keys()].map(key => [key, key]).concat(Object.entries(aliases))) {
  const move = result.createAnimation(name);
  for (const { bone, target, input, output } of tracks.get(from)) {
    const sampler = result.createAnimationSampler().setInput(input).setOutput(output);
    move.addSampler(sampler).addChannel(result.createAnimationChannel().setTargetNode(bone).setTargetPath(target).setSampler(sampler));
  }
}

const target = path.join(import.meta.dirname, '../src/FallenKeep/Assets', beast.file);
fs.mkdirSync(path.dirname(target), { recursive: true });
await io.write(target, result);
console.log(`${beast.file}: ${(fs.statSync(target).size / 1e6).toFixed(1)} MB, ${triangles} triangles`);
