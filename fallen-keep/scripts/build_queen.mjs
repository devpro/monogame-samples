// Gives the Veiled Queen a skeleton and her moves. Her file is a statue of a million triangles, in a gown that no pair of legs could move.
// So she glides over the ground, and the gown has bones of its own, which swing after her.
// The result is in git, so this script only runs again to change a move:
//   npm install --prefix <packages> @gltf-transform/core@4 @gltf-transform/extensions@4 @gltf-transform/functions@4 meshoptimizer three@0.180.0 sharp
//   node fallen-keep/scripts/build_queen.mjs <packages> <original .glb>

import fs from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, source] = process.argv.slice(2);
const folder = path.resolve(packages);
const require = createRequire(path.join(folder, 'package.json'));
const load = async id => {
  const module = await import(pathToFileURL(require.resolve(id)));
  return module.default?.Document || module.default?.weld || module.default?.MeshoptSimplifier ? module.default : module;
};
const { Document, NodeIO } = await load('@gltf-transform/core');
const { ALL_EXTENSIONS } = await load('@gltf-transform/extensions');
const { dedup, flatten, join, simplify, weld } = await load('@gltf-transform/functions');
const { MeshoptSimplifier } = await load('meshoptimizer');
const { Matrix4, Quaternion, Vector3 } = await import(pathToFileURL(path.join(folder, 'node_modules/three/build/three.module.js')));
const sharp = require('sharp');
const assets = path.join(import.meta.dirname, '../src/FallenKeep/Assets');

const FRAME = 1 / 30;
const TRIANGLES = 64000;
const [ACROSS, UP] = [new Vector3(1, 0, 0), new Vector3(0, 1, 0)];
// moves the statue, so that her feet stand on the middle of the ground
const [LOW, BACK] = [0.92, 0.15];
const [WAIST, FOLDS] = [0.98, 8];

// places the joints by hand, read from pictures of the statue in meters
const joints = {
  Hips: [null, [0, 0.98, 0.03]],
  Spine: ['Hips', [0, 1.10, 0.05]],
  Chest: ['Spine', [-0.01, 1.27, 0.04]],
  Neck: ['Chest', [-0.02, 1.50, 0]],
  Head: ['Neck', [-0.02, 1.60, 0.01]],
  LeftArm: ['Chest', [0.136, 1.41, -0.02]],
  LeftForeArm: ['LeftArm', [0.19, 1.22, -0.01]],
  LeftHand: ['LeftForeArm', [0.255, 1.42, 0.10]],
  RightArm: ['Chest', [-0.188, 1.41, -0.01]],
  RightForeArm: ['RightArm', [-0.225, 1.22, 0.025]],
  RightHand: ['RightForeArm', [-0.345, 1.11, 0.14]],
  Sword: ['RightHand', [-0.385, 1.06, 0.185]]
};
const levels = [[0.95, 0.17, 0.01], [0.64, 0.29, -0.05], [0.32, 0.42, -0.11]];
const angleOf = fold => fold * Math.PI * 2 / FOLDS;
for (let fold = 0; fold < FOLDS; fold++) {
  levels.forEach(([height, wide, z], level) => {
    joints[`Gown${fold}${level}`] = [level === 0 ? 'Hips' : `Gown${fold}${level - 1}`, [Math.sin(angleOf(fold)) * wide, height, z + Math.cos(angleOf(fold)) * wide * 0.75]];
  });
}
const names = Object.keys(joints);
const parents = names.map(name => names.indexOf(joints[name][0]));
const rest = names.map(name => new Vector3(...joints[name][1]));
const indexOf = name => names.indexOf(name);
const at = name => rest[indexOf(name)];

const document = await new NodeIO().registerExtensions(ALL_EXTENSIONS).read(source);
const root = document.getRoot();
for (const primitive of root.listMeshes().flatMap(mesh => mesh.listPrimitives())) {
  ['NORMAL', 'TANGENT', 'TEXCOORD_1'].forEach(semantic => primitive.setAttribute(semantic, null));
}
await document.transform(dedup(), flatten(), join({ keepNamed: false }), weld());
const [primitive] = root.listMeshes().flatMap(mesh => mesh.listPrimitives());
await MeshoptSimplifier.ready;
await document.transform(simplify({ simplifier: MeshoptSimplifier, ratio: TRIANGLES * 3 / primitive.getIndices().getCount(), error: 0.01 }));
const world = new Matrix4().makeTranslation(0, LOW, -BACK).multiply(new Matrix4().fromArray(root.listNodes().find(node => node.getMesh()).getWorldMatrix()));
const count = primitive.getAttribute('POSITION').getCount();
const places = Array.from({ length: count }, (_, i) => new Vector3(...primitive.getAttribute('POSITION').getElement(i, [])).applyMatrix4(world));
const indices = primitive.getIndices().getArray();

// gives each bone of the body its line and how thick the body is around it
const bones = [
  ['Hips', at('Hips'), at('Spine'), 0.11], ['Spine', at('Spine'), at('Chest'), 0.10], ['Chest', at('Chest'), new Vector3(-0.02, 1.42, 0.01), 0.13],
  ['Neck', at('Neck'), at('Head'), 0.07], ['Head', at('Head'), new Vector3(-0.02, 1.87, 0.01), 0.09],
  ...['Left', 'Right'].flatMap(side => [
    [`${side}Arm`, at(`${side}Arm`), at(`${side}ForeArm`), 0.05], [`${side}ForeArm`, at(`${side}ForeArm`), at(`${side}Hand`), 0.04],
    [`${side}Hand`, at(`${side}Hand`), side === 'Left' ? new Vector3(0.32, 1.52, 0.12) : new Vector3(-0.40, 1.03, 0.21), 0.035]
  ])
];

const ease = value => { const share = Math.min(1, Math.max(0, value)); return share * share * (3 - 2 * share); };

function measure(point, from, to) {
  const way = to.clone().sub(from);
  const share = Math.min(1, Math.max(0, point.clone().sub(from).dot(way) / way.lengthSq()));
  return point.distanceTo(from.clone().addScaledVector(way, share));
}

/** Ties a point of the body to the bones around it, and a point of the gown to the folds beside it. */
function weigh(point) {
  const near = bones.map(([, from, to, thick]) => measure(point, from, to) - thick);
  const least = Math.min(...near);
  const own = near.map(distance => Math.exp(-(distance - least) / 0.02));
  const sum = own.reduce((total, value) => total + value, 0);
  const weights = new Array(names.length).fill(0);
  bones.forEach(([name], i) => { weights[indexOf(name)] = own[i] / sum; });
  // leaves the bare arms alone, but takes the cloth that hangs below them
  const bare = bones.reduce((total, [name], i) => total + (/ForeArm|Hand/.test(name) && near[i] < 0.02 ? own[i] / sum : 0), 0);
  const gown = ease((WAIST + 0.12 - point.y) / 0.2) * (1 - bare);
  if (gown <= 0) {
    return weights;
  }
  const middle = levels[0][2] + (levels[2][2] - levels[0][2]) * Math.min(1, Math.max(0, (0.95 - point.y) / 0.63));
  const [x, z] = [point.x, (point.z - middle) / 0.75];
  const loose = gown * ease(Math.hypot(x, z) / 0.16);
  const turn = (Math.atan2(x, z) / (Math.PI * 2) * FOLDS + FOLDS) % FOLDS;
  const [fold, side] = [Math.floor(turn), turn - Math.floor(turn)];
  const step = Math.min(2, Math.max(0, (0.80 - point.y) / 0.32));
  const [level, down] = [Math.min(1, Math.floor(step)), step - Math.min(1, Math.floor(step))];
  weights.forEach((value, i) => { weights[i] = value * (1 - gown); });
  weights[indexOf('Hips')] += gown - loose;
  for (const [index, share] of [[fold % FOLDS, 1 - side], [(fold + 1) % FOLDS, side]]) {
    weights[indexOf(`Gown${index}${level}`)] += loose * share * (1 - down);
    weights[indexOf(`Gown${index}${level + 1}`)] += loose * share * down;
  }
  return weights;
}

// joins the corners of one place, and mixes the weights with those around, so that no fold tears
const keys = new Map();
const spot = places.map(point => {
  const key = point.toArray().map(value => value.toFixed(5)).join();
  return keys.get(key) ?? (keys.set(key, keys.size), keys.size - 1);
});
const around = Array.from({ length: keys.size }, () => new Set());
const normals = Array.from({ length: keys.size }, () => new Vector3());
for (let i = 0; i < indices.length; i += 3) {
  const corners = [0, 1, 2].map(k => indices[i + k]);
  const [a, b, c] = corners.map(corner => spot[corner]);
  [[a, b], [b, c], [c, a]].forEach(([from, to]) => around[from].add(to) && around[to].add(from));
  const cross = places[corners[1]].clone().sub(places[corners[0]]).cross(places[corners[2]].clone().sub(places[corners[0]]));
  [a, b, c].forEach(corner => normals[corner].add(cross));
}
let weights = Array.from({ length: keys.size });
places.forEach((point, i) => weights[spot[i]] ??= weigh(point));
for (let round = 0; round < 14; round++) {
  weights = weights.map((own, i) => {
    const others = [...around[i]];
    return others.length === 0 ? own : own.map((value, k) => value * 0.5 + others.reduce((sum, other) => sum + weights[other][k], 0) / others.length * 0.5);
  });
}

const children = names.map((_, i) => names.map((_, k) => k).filter(k => { for (let p = k; p >= 0; p = parents[p]) { if (p === i) { return true; } } return false; }));
// is the way of the blade in her resting hand
const bladeWay = new Vector3(0, -1, 0);
// a pose holds how far each bone has turned from the statue, and how far she has moved
const still = { turns: names.map(() => new Quaternion()), move: new Vector3() };

function apply(pose, name, rotation) {
  const turns = [...pose.turns];
  children[indexOf(name)].forEach(i => { turns[i] = rotation.clone().multiply(turns[i]); });
  return { turns, move: pose.move };
}

/** Turns a bone with all that hangs on it, around an axis of the game. */
const turn = (pose, name, axis, angle) => apply(pose, name, new Quaternion().setFromAxisAngle(axis, angle));

/** Points a bone to a place around her. */
function aim(pose, name, next, way) {
  const own = (next ? at(next).clone().sub(at(name)).normalize() : bladeWay.clone()).applyQuaternion(pose.turns[indexOf(name)]);
  return apply(pose, name, new Quaternion().setFromUnitVectors(own, new Vector3(...way).normalize()));
}

const arm = (pose, side, upper, fore) => aim(aim(pose, `${side}Arm`, `${side}ForeArm`, upper), `${side}ForeArm`, `${side}Hand`, fore);
const wield = (pose, upper, fore, blade) => aim(arm(pose, 'Right', upper, fore), 'Sword', null, blade);
const shift = (pose, x, y, z) => ({ turns: pose.turns, move: pose.move.clone().add(new Vector3(x, y, z)) });

/** Bends the back forward, and lifts the head again, so that the veil goes on looking at the knight. */
function bow(pose, angle, look = 0.8) {
  const bent = ['Spine', 'Chest'].reduce((sum, name) => turn(sum, name, ACROSS, angle / 2), pose);
  return turn(turn(bent, 'Neck', ACROSS, -angle * look / 2), 'Head', ACROSS, -angle * look / 2);
}

/** Turns the chest to a side, and keeps the head to the front. */
function twist(pose, angle) {
  const turned = turn(turn(turn(pose, 'Hips', UP, angle * 0.3), 'Spine', UP, angle * 0.35), 'Chest', UP, angle * 0.35);
  return turn(turned, 'Neck', UP, -angle * 0.8);
}

/**
 * Lets the gown swing: a slow wave goes around and down.
 * @param drag How far the cloth stays behind, along X and Z.
 * @param flare How far it opens to all sides.
 * @param spread How far it lies on the floor, from 0 to 1.
 */
function flow(pose, wave, { depth = 0.07, drag = [0, 0], flare = 0, spread = 0 } = {}) {
  let result = pose;
  for (let fold = 0; fold < FOLDS; fold++) {
    levels.forEach((_, level) => {
      const out = new Vector3(Math.sin(angleOf(fold)), 0, Math.cos(angleOf(fold)));
      const lift = depth * (0.4 + level * 0.5) * Math.sin(wave - level * 0.9 + fold * Math.PI / 2) + flare * (level === 0 ? 0.5 : 0.25) + spread * [1.02, 0.13, 0.02][level];
      const pulled = new Vector3(drag[0], 0, drag[1]).multiplyScalar(level === 0 ? 0.3 : 0.35);
      // keeps the cloth in front off her legs
      pulled.multiplyScalar(pulled.dot(out) < 0 ? 0.55 : 1);
      const swing = out.multiplyScalar(lift).add(pulled);
      const angle = swing.length();
      if (angle > 1e-5) {
        result = turn(result, `Gown${fold}${level}`, new Vector3(-swing.z, 0, swing.x).divideScalar(angle), angle);
      }
    });
  }
  return result;
}

const mix = (a, b, share) => ({ turns: a.turns.map((value, i) => value.clone().slerp(b.turns[i], share)), move: a.move.clone().lerp(b.move, share) });
const chain = keys => time => {
  const next = keys.findIndex(([when]) => when >= time);
  return next <= 0 ? (next === 0 ? keys[0][1] : keys.at(-1)[1]) : mix(keys[next - 1][1], keys[next][1], ease((time - keys[next - 1][0]) / (keys[next][0] - keys[next - 1][0])));
};
const blend = keys => time => {
  const next = keys.findIndex(([when]) => when >= time);
  return next <= 0 ? keys.at(next)[1] : keys[next - 1][1] + (keys[next][1] - keys[next - 1][1]) * ease((time - keys[next - 1][0]) / (keys[next][0] - keys[next - 1][0]));
};

const hover = shift(still, 0, 0.10, 0);
const calm = wield(hover, [-0.25, -0.95, 0.1], [-0.45, -0.75, 0.45], [-0.25, -0.62, 0.74]);
const ready = arm(wield(bow(twist(hover, -0.2), 0.08), [-0.45, -0.75, 0.3], [-0.05, 0.05, 1], [0.12, 0.30, 0.95]), 'Left', [0.6, -0.6, 0.25], [0.25, 0.75, 0.6]);
const breathe = (base, length) => [length, time => {
  const wave = time / length * Math.PI * 2;
  return flow(shift(bow(base, Math.sin(wave) * 0.03), 0, Math.sin(wave) * 0.035, 0), wave);
}, true];
const glide = (length, lean, drag, depth) => [length, time => {
  const wave = time / length * Math.PI * 2;
  return flow(shift(turn(bow(ready, lean * 0.4), 'Hips', ACROSS, lean), 0, Math.sin(wave) * 0.03, 0), wave, { depth, drag: [0, -drag] });
}, true];

/** Shows an attack from its poses, with the gown that stays behind. */
const strike = (length, keys, drags, flares = [[0, 0], [length, 0]], spreads = [[0, 0], [length, 0]]) => [length, time => flow(chain(keys)(time), time * 5, {
  depth: 0.06, drag: [blend(drags.map(([when, x]) => [when, x]))(time), blend(drags.map(([when, , z]) => [when, z]))(time)], flare: blend(flares)(time), spread: blend(spreads)(time)
})];

const sweepBack = arm(wield(bow(twist(hover, -0.85), -0.08), [-0.85, 0.45, -0.2], [-0.45, 0.85, -0.25], [-0.45, 0.65, -0.65]), 'Left', [0.45, -0.3, 0.8], [0.1, 0.35, 0.9]);
const sweepHit = arm(wield(bow(twist(shift(hover, 0, -0.03, 0.1), 0.15), 0.2), [-0.35, 0, 0.95], [0.05, 0, 1], [0, -0.05, 1]), 'Left', [0.8, -0.5, 0.1], [0.7, 0.3, 0.4]);
const sweepOver = arm(wield(bow(twist(shift(hover, 0, -0.04, 0.12), 0.8), 0.22), [0.25, -0.3, 0.9], [0.8, -0.2, 0.5], [0.95, -0.12, 0.05]), 'Left', [0.8, -0.4, -0.4], [0.7, 0.2, -0.2]);
const returnBack = arm(wield(bow(twist(hover, 0.85), 0), [0.35, 0.05, 0.9], [0.85, 0.45, 0.2], [0.65, 0.55, -0.5]), 'Left', [0.8, -0.4, -0.4], [0.7, 0.4, -0.1]);
const returnOver = arm(wield(bow(twist(shift(hover, 0, -0.02, 0.1), -0.75), 0.12), [-0.9, 0.0, 0.4], [-0.95, 0.05, 0.2], [-0.95, 0.05, -0.2]), 'Left', [0.6, -0.4, 0.6], [0.3, 0.5, 0.7]);
const thrustBack = arm(wield(turn(bow(twist(hover, -0.7), -0.05), 'Hips', ACROSS, -0.12), [-0.7, -0.15, -0.65], [-0.1, 0.35, 0.9], [0.10, 0.02, 1]), 'Left', [0.4, -0.1, 0.9], [0.1, 0.3, 0.95]);
const thrustOut = arm(wield(turn(bow(twist(hover, 0.45), 0.12), 'Hips', ACROSS, 0.42), [-0.12, 0.1, 1], [0, 0.05, 1], [0, -0.03, 1]), 'Left', [0.75, -0.3, -0.6], [0.6, 0.1, -0.7]);
const spinArm = arm(wield(bow(hover, 0.12), [-0.95, -0.05, 0.25], [-0.98, 0, 0.15], [-1, 0.02, 0.05]), 'Left', [0.9, -0.1, -0.2], [0.8, 0.5, 0]);
const risen = arm(wield(shift(bow(still, -0.22, 0), 0, 0.55, 0), [-0.75, 0.55, 0.1], [-0.35, 0.9, 0.2], [-0.15, 0.98, 0.1]), 'Left', [0.75, 0.55, 0.1], [0.4, 0.9, 0.2]);
const flinch = arm(wield(bow(twist(shift(hover, 0, 0.02, -0.12), 0.25), -0.28, 0.2), [-0.8, -0.4, 0.1], [-0.6, 0.1, 0.6], [-0.5, 0.2, 0.8]), 'Left', [0.6, -0.2, 0.7], [-0.1, 0.8, 0.6]);
const dazed = arm(wield(bow(shift(still, 0, -0.10, -0.1), 0.6, 0), [-0.3, -0.95, 0.15], [-0.15, -0.9, 0.3], [-0.6, -0.55, 0.6]), 'Left', [0.35, -0.9, 0.2], [-0.1, -0.4, 0.9]);
// sinks down in the middle of the gown, which spreads over the floor
const opened = arm(wield(bow(shift(still, 0, 0.30, 0), -0.25, 0), [-0.85, 0.2, 0.2], [-0.85, 0.3, 0.3], [-0.7, 0.3, 0.5]), 'Left', [0.85, 0.2, 0.2], [0.8, 0.5, 0.2]);
const sunk = arm(wield(bow(shift(still, 0, -0.74, 0), 0.55, -0.4), [-0.55, -0.8, 0.35], [-0.5, -0.55, 0.65], [-0.75, -0.18, 0.65]), 'Left', [0.45, -0.8, 0.4], [0.1, -0.6, 0.8]);
const laid = arm(wield(bow(shift(still, 0, -0.77, 0), 1.15, -0.35), [-0.55, -0.5, 0.7], [-0.45, -0.30, 0.85], [-0.80, -0.01, 0.6]), 'Left', [0.5, -0.5, 0.7], [0.25, -0.30, 0.9]);

const none = [[0, 0, 0], [9, 0, 0]];
const spinTurn = blend([[0, 0], [0.46, -0.75], [0.62, 0.4], [0.86, Math.PI * 2 - 0.8], [1.15, Math.PI * 2]]);
const moves = {
  Idle: breathe(calm, 4),
  Ready: breathe(ready, 2.6),
  Walk: glide(2.2, 0.06, 0.25, 0.09),
  Jog: glide(1.7, 0.16, 0.55, 0.11),
  Sprint: glide(1.4, 0.26, 0.8, 0.12),
  SweepA: strike(1.1, [[0, ready], [0.30, sweepBack], [0.38, sweepBack], [0.48, sweepHit], [0.58, sweepOver], [0.72, sweepOver], [1.1, ready]],
    [[0, 0, 0], [0.38, 0.2, 0.1], [0.56, -0.5, -0.5], [1.1, 0, 0]]),
  SweepB: strike(1.1, [[0, ready], [0.30, returnBack], [0.38, returnBack], [0.48, sweepHit], [0.58, returnOver], [0.72, returnOver], [1.1, ready]],
    [[0, 0, 0], [0.38, -0.2, 0.1], [0.56, 0.5, -0.5], [1.1, 0, 0]]),
  Thrust: strike(1.6, [[0, ready], [0.42, thrustBack], [0.56, thrustBack], [0.68, thrustOut], [1.0, thrustOut], [1.6, ready]],
    [[0, 0, 0], [0.5, 0, 0.35], [0.72, 0, -1.3], [0.98, 0, -0.9], [1.2, 0, 0.3], [1.6, 0, 0]]),
  Spin: [1.6, time => turn(flow(chain([[0, ready], [0.40, sweepBack], [0.50, spinArm], [0.92, spinArm], [1.6, ready]])(time), time * 6, {
    flare: blend([[0, 0], [0.45, 0], [0.75, 0.75], [1.05, 0.45], [1.6, 0]])(time)
  }), 'Hips', UP, spinTurn(time))],
  Rise: strike(2.4, [[0, ready], [0.8, risen], [1.7, shift(risen, 0, 0.05, 0)], [2.4, ready]], none, [[0, 0], [0.8, 0.5], [1.7, 0.4], [2.4, 0]]),
  Hurt: strike(0.55, [[0, ready], [0.13, flinch], [0.55, ready]], [[0, 0, 0], [0.16, 0, 0.6], [0.55, 0, 0]]),
  Broken: strike(1.1, [[0, ready], [0.15, flinch], [0.42, dazed], [0.78, bow(dazed, 0.05)], [1.1, ready]], none, [[0, 0], [0.42, 0.25], [1.1, 0]]),
  Death: strike(4.2, [[0, ready], [0.25, flinch], [1.1, opened], [1.7, opened], [2.7, sunk], [3.1, sunk], [4.2, laid]], none, [[0, 0], [1.1, 0.3], [1.7, 0.3], [2.7, 0]], [[0, 0], [1.7, 0], [2.7, 1], [4.2, 1]])
};

/** Places the bones of a pose. */
function getWorld(pose) {
  const result = [];
  names.forEach((_, i) => {
    const parent = parents[i];
    result.push({
      position: parent < 0 ? rest[i].clone().add(pose.move) : rest[i].clone().sub(rest[parent]).applyQuaternion(pose.turns[parent]).add(result[parent].position),
      rotation: pose.turns[i]
    });
  });
  return result;
}

const result = new Document();
const buffer = result.createBuffer();
const store = (type, array) => result.createAccessor().setType(type).setArray(array).setBuffer(buffer);
const floats = (type, values) => store(type, new Float32Array(values));
const scene = result.createScene();
const restLocals = rest.map((place, i) => (parents[i] < 0 ? place.clone() : place.clone().sub(rest[parents[i]])).toArray());
const nodes = names.map((name, i) => result.createNode(name).setTranslation(restLocals[i]));
nodes.forEach((node, i) => (parents[i] < 0 ? scene : nodes[parents[i]]).addChild(node));
const skin = result.createSkin().setInverseBindMatrices(floats('MAT4', rest.flatMap(place => new Matrix4().makeTranslation(-place.x, -place.y, -place.z).toArray())));
nodes.forEach(node => skin.addJoint(node));

for (const [name, [length, getPose, isLoop]] of Object.entries(moves)) {
  const steps = Math.round(length / FRAME);
  const times = Array.from({ length: steps + 1 }, (_, i) => i * length / steps);
  const locals = times.map(time => {
    const pose = getWorld(getPose(isLoop && time === length ? 0 : time));
    return pose.map(({ position, rotation }, i) => {
      const back = parents[i] < 0 ? new Quaternion() : pose[parents[i]].rotation.clone().invert();
      return { translation: (parents[i] < 0 ? position : position.clone().sub(pose[parents[i]].position).applyQuaternion(back)).toArray(), rotation: back.multiply(rotation).toArray() };
    });
  });
  const input = floats('SCALAR', times);
  for (const own of [name, ...{ Walk: ['WalkCalm'], Jog: ['Run'], Sprint: ['SprintCalm'] }[name] ?? []]) {
    const move = result.createAnimation(own);
    nodes.forEach((node, i) => {
      for (const [channel, type] of [['translation', 'VEC3'], ['rotation', 'VEC4']]) {
        const values = locals.map(frame => frame[i][channel]);
        const own = channel === 'translation' ? restLocals[i] : [0, 0, 0, 1];
        if (values.some(value => value.some((number, k) => Math.abs(number - own[k]) > 1e-5))) {
          const sampler = result.createAnimationSampler().setInput(input).setOutput(floats(type, values.flat()));
          move.addSampler(sampler).addChannel(result.createAnimationChannel().setTargetNode(node).setTargetPath(channel).setSampler(sampler));
        }
      }
    });
  }
}

async function copy(texture, size, change = image => image) {
  const image = change(sharp(texture.getImage()).removeAlpha().resize(size, size, { fit: 'inside', withoutEnlargement: true }));
  return result.createTexture().setMimeType('image/jpeg').setImage(await image.jpeg({ quality: 90, chromaSubsampling: '4:4:4', mozjpeg: true }).toBuffer());
}

async function addPart(name, old, sizes, data) {
  // fills the red of the surface, which the game reads as the light that reaches a corner
  const material = result.createMaterial(name).setMetallicFactor(old.getMetallicFactor()).setRoughnessFactor(old.getRoughnessFactor())
    .setBaseColorTexture(await copy(old.getBaseColorTexture(), sizes[0])).setNormalTexture(await copy(old.getNormalTexture(), sizes[1]))
    .setMetallicRoughnessTexture(await copy(old.getMetallicRoughnessTexture(), sizes[2], image => image.linear([0, 1, 1], [255, 0, 0])));
  const part = result.createPrimitive().setMaterial(material).setIndices(store('SCALAR', new Uint16Array(data.indices))).setAttribute('JOINTS_0', store('VEC4', new Uint8Array(data.bones)));
  for (const [semantic, type, values] of [['POSITION', 'VEC3', data.places], ['NORMAL', 'VEC3', data.normals], ['TEXCOORD_0', 'VEC2', data.coordinates], ['WEIGHTS_0', 'VEC4', data.weights]]) {
    part.setAttribute(semantic, floats(type, values));
  }
  scene.addChild(result.createNode(name).setMesh(result.createMesh(name).addPrimitive(part)).setSkin(skin));
  console.log(`${name}: ${data.indices.length / 3} triangles, ${data.places.length / 3} corners`);
}

const best = weights.map(own => own.map((value, k) => [value, k]).sort((a, b) => b[0] - a[0]).slice(0, 4));
const sums = best.map(list => list.reduce((sum, [value]) => sum + value, 0));
await addPart('Body', primitive.getMaterial(), [4096, 2048, 1024], {
  indices, places: places.flatMap(place => place.toArray()), normals: spot.flatMap(i => normals[i].clone().normalize().toArray()), coordinates: primitive.getAttribute('TEXCOORD_0').getArray(),
  bones: spot.flatMap(i => best[i].map(([, k]) => k)), weights: spot.flatMap(i => best[i].map(([value]) => value / sums[i]))
});

// takes the long sword of Poly Haven, whose blade goes along -Z in its file, and turns it down into her hand
const estoc = (await new NodeIO().read(path.join(assets, 'Castle/antique_estoc/antique_estoc.gltf'))).getRoot().listMeshes()[0].listPrimitives()[0];
const inHand = new Matrix4().makeTranslation(...at('Sword').toArray()).multiply(new Matrix4().makeRotationX(-Math.PI / 2)).multiply(new Matrix4().makeTranslation(0, 0, -0.09));
const read = (semantic, change) => Array.from({ length: estoc.getAttribute(semantic).getCount() }, (_, i) => change(new Vector3(...estoc.getAttribute(semantic).getElement(i, []))).toArray()).flat();
const corners = estoc.getAttribute('POSITION').getCount();
await addPart('Sword', estoc.getMaterial(), [1024, 1024, 1024], {
  indices: estoc.getIndices().getArray(), places: read('POSITION', value => value.applyMatrix4(inHand)), normals: read('NORMAL', value => value.transformDirection(inHand)),
  coordinates: estoc.getAttribute('TEXCOORD_0').getArray(),
  bones: Array.from({ length: corners }, () => [indexOf('Sword'), 0, 0, 0]).flat(), weights: Array.from({ length: corners }, () => [1, 0, 0, 0]).flat()
});

const target = path.join(assets, 'Queen/queen.glb');
fs.mkdirSync(path.dirname(target), { recursive: true });
await new NodeIO().write(target, result);
console.log(`${names.length} bones, ${(fs.statSync(target).size / 1e6).toFixed(1)} MB`);
