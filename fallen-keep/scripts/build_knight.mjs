// Makes the glTF file of the knight from the FBX files of Stride, and gives it the moves of the animation libraries of Quaternius.
// The result is in git, so this script only runs again to add a move:
//   node fallen-keep/scripts/build_knight.mjs <folder with the npm package three> <Knight folder of Stride> <library 1 .glb> <library 2 .glb>
// The game reads glTF only, because a reader of FBX is a large native library that few versions of Linux can load.

import fs from 'node:fs';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, knightFolder, library1, library2] = process.argv.slice(2);
const target = path.join(import.meta.dirname, '../src/FallenKeep/Assets/Knight/knight.glb');
const framesPerSecond = 30;
const centimeter = 0.01;

// gives the reader the few names of a browser that it asks for, although no image is read here
globalThis.window = globalThis;
globalThis.self = globalThis;
globalThis.document = { createElementNS: () => ({ addEventListener() {}, removeEventListener() {} }) };
const load = file => import(pathToFileURL(path.join(packages, 'node_modules/three', file)));
const THREE = await load('build/three.module.js');
const { FBXLoader } = await load('examples/jsm/loaders/FBXLoader.js');
const { Matrix4, Quaternion, Vector3 } = THREE;

// lists the moves: the name in the game, the library, the name there, if the sword stays on the back, and the first and the last frame
const moves = [
  ['Walk', library1, 'Walk_Formal_Loop'],
  ['WalkCalm', library1, 'Walk_Formal_Loop', true],
  ['Jog', library1, 'Jog_Fwd_Loop'],
  ['Sprint', library1, 'Sprint_Loop'],
  ['SprintCalm', library1, 'Sprint_Loop', true],
  ['Roll', library1, 'Roll'],
  ['RollCalm', library1, 'Roll', true],
  ['Ready', library1, 'Sword_Idle'],
  ['SlashA', library2, 'Sword_Regular_A'],
  ['SlashARest', library2, 'Sword_Regular_A_Rec'],
  ['SlashB', library2, 'Sword_Regular_B'],
  ['SlashBRest', library2, 'Sword_Regular_B_Rec'],
  ['SlashC', library2, 'Sword_Regular_C'],
  ['Heavy', library1, 'Sword_Attack'],
  ['Thrust', library2, 'Sword_Dash_RM'],
  ['Hurt', library1, 'Hit_Chest'],
  ['Death', library1, 'Death01'],
  ['KneelDown', library1, 'Fixing_Kneeling', true, 0, 30],
  ['Kneel', library1, 'Fixing_Kneeling', true, 30, 110],
  ['Block', library2, 'Sword_Block'],
  ['Broken', library2, 'Idle_Shield_Break'],
  ['Crouch', library1, 'Crouch_Idle_Loop', true],
  ['CrouchWalk', library1, 'Crouch_Fwd_Loop', true]
];

// pairs the bones: the one of the knight, the one of the first library, the one of the second, and the bone that shows where it points
const pairs = [
  ['CenterRoot', 'DEF-hips', 'pelvis'],
  ['CenterSpineA', 'DEF-spine.001', 'spine_01'],
  ['CenterSpineB', 'DEF-spine.003', 'spine_03'],
  ['CenterNeck', 'DEF-neck', 'neck_01'],
  ['CenterHead', 'DEF-head', 'Head'],
  ...[['Left', 'L', 'l'], ['Right', 'R', 'r']].flatMap(([side, a, b]) => [
    [`${side}Collar`, `DEF-shoulder.${a}`, `clavicle_${b}`],
    [`${side}Shoulder`, `DEF-upper_arm.${a}`, `upperarm_${b}`, `${side}Elbow`],
    [`${side}Elbow`, `DEF-forearm.${a}`, `lowerarm_${b}`, `${side}Hand`],
    [`${side}Hand`, `DEF-hand.${a}`, `hand_${b}`, `${side}MiddleFingerA`],
    [`${side}Hip`, `DEF-thigh.${a}`, `thigh_${b}`, `${side}Knee`],
    [`${side}Knee`, `DEF-shin.${a}`, `calf_${b}`, `${side}Foot`],
    [`${side}Foot`, `DEF-foot.${a}`, `foot_${b}`],
    [`${side}MiddleToe`, `DEF-toe.${a}`, `ball_${b}`],
    ...['Thumb', 'IndexFinger', 'MiddleFinger', 'RingFinger', 'PinkyFinger'].flatMap(finger => {
      const short = finger.replace('Finger', '').toLowerCase();
      const first = short === 'thumb' ? 'thumb' : `f_${short}`;
      return ['A', 'B', 'C'].map((joint, i) => [
        `${side}${finger}${joint}`, `DEF-${first}.0${i + 1}.${a}`, `${short}_0${i + 1}_${b}`, joint === 'C' ? undefined : `${side}${finger}${i === 0 ? 'B' : 'C'}`
      ]);
    })
  ])
];

const simplify = name => name.replace(/^(c100)?chr/, '');

function readFbx(file) {
  const bytes = fs.readFileSync(path.join(knightFolder, file));
  const scene = new FBXLoader().parse(bytes.buffer.slice(bytes.byteOffset, bytes.byteOffset + bytes.byteLength), '');
  scene.updateMatrixWorld(true);
  return scene;
}

/** Finds the first bone of each name, because the reader repeats a bone for each mesh that follows it. */
function findBones(scene) {
  const bones = new Map();
  scene.traverse(object => {
    const name = simplify(object.name);
    if (object.isBone && !bones.has(name)) {
      bones.set(name, object);
    }
  });
  return bones;
}

function split(matrix) {
  const [position, rotation, scale] = [new Vector3(), new Quaternion(), new Vector3()];
  matrix.decompose(position, rotation, scale);
  return { position, rotation };
}

const scene = readFbx('knight.fbx');
const bones = findBones(scene);
const names = [...bones.keys()];
const parents = names.map(name => {
  for (let parent = bones.get(name).parent; parent; parent = parent.parent) {
    const found = names.indexOf(simplify(parent.name));
    if (parent.isBone && found >= 0 && names[found] !== name) {
      return found;
    }
  }
  return -1;
});

// takes the pose in which each bone was tied to the skin
const bind = new Map(names.map(name => [name, bones.get(name).matrixWorld.clone()]));
// hides a flask inside the chest, because the game has no way to show a part of a model for one move only
parents.push(names.indexOf('CenterSpineB'));
names.push('Flask');
const meshes = [];
scene.traverse(object => {
  if (object.isSkinnedMesh) {
    meshes.push(object);
    object.skeleton.bones.forEach((bone, i) => bind.set(simplify(bone.name), object.skeleton.boneInverses[i].clone().invert()));
  }
});
const chest = split(bind.get('CenterSpineB')).position;
bind.set('Flask', new Matrix4().makeTranslation(chest.x, chest.y, chest.z));
const rest = new Map([...bind].map(([name, matrix]) => [name, split(matrix)]));

/** Joins the meshes that share their images, and stores each different corner once. */
function readPart(isSword) {
  const part = { positions: [], normals: [], coordinates: [], joints: [], weights: [], indices: [] };
  const known = new Map();
  const vector = new Vector3();
  for (const mesh of meshes.filter(mesh => /SWORD/.test(mesh.name) === isSword)) {
    const { position, normal, uv, skinIndex, skinWeight } = mesh.geometry.attributes;
    for (let i = 0; i < position.count; i++) {
      const place = vector.fromBufferAttribute(position, i).applyMatrix4(mesh.bindMatrix).toArray().map(value => Math.round(value * 1000) / 1000 * centimeter);
      const direction = vector.fromBufferAttribute(normal, i).transformDirection(mesh.bindMatrix).toArray();
      const joints = [0, 1, 2, 3].map(k => {
        const weight = skinWeight.getComponent(i, k);
        return weight > 0 ? names.indexOf(simplify(mesh.skeleton.bones[skinIndex.getComponent(i, k)].name)) : 0;
      });
      const weights = [0, 1, 2, 3].map(k => skinWeight.getComponent(i, k));
      const total = weights.reduce((sum, weight) => sum + weight, 0);
      const coordinate = [uv.getX(i), 1 - uv.getY(i)];
      const key = [place, direction.map(value => value.toFixed(2)), coordinate.map(value => value.toFixed(4)), joints].join();
      if (!known.has(key)) {
        known.set(key, known.size);
        part.positions.push(...place);
        part.normals.push(...direction);
        part.coordinates.push(...coordinate);
        part.joints.push(...joints);
        part.weights.push(...weights.map(weight => weight / total));
      }
      part.indices.push(known.get(key));
    }
  }
  return part;
}

const parts = [['Knight', readPart(false)], ['Sword', readPart(true)], ['Flask', turnFlask()]];

/** Turns the line of a small bottle around its axis. All of it shows one red spot of the image of the armour. */
function turnFlask() {
  const line = [[0, -9], [3.6, -8.6], [4.4, -6], [4.2, -1], [2.2, 3], [1.4, 4.2], [1.4, 7], [2, 7.2], [2, 8.4], [0, 8.4]];
  const sides = 16;
  const part = { positions: [], normals: [], coordinates: [], joints: [], weights: [], indices: [] };
  line.forEach(([radius, height], i) => {
    const [before, after] = [line[Math.max(0, i - 1)], line[Math.min(line.length - 1, i + 1)]];
    const slope = new Vector3(after[1] - before[1], before[0] - after[0], 0).normalize();
    for (let k = 0; k < sides; k++) {
      const [cos, sin] = [Math.cos(k * 2 * Math.PI / sides), Math.sin(k * 2 * Math.PI / sides)];
      part.positions.push(...[chest.x + radius * cos, chest.y + height, chest.z + radius * sin].map(value => value * centimeter));
      part.normals.push(slope.x * cos, slope.y, slope.x * sin);
      // spreads the points a little over the spot, because the shader cannot shape a surface without a direction in the image
      part.coordinates.push(0.609 + 0.012 * Math.abs(k / sides * 2 - 1), 0.884 + 0.012 * (height + 9) / 18);
      part.joints.push(names.indexOf('Flask'), 0, 0, 0);
      part.weights.push(1, 0, 0, 0);
      if (i > 0) {
        const [a, b] = [i * sides + k, i * sides + (k + 1) % sides];
        part.indices.push(a, b, a - sides, b, b - sides, a - sides);
      }
    }
  });
  return part;
}

/** Places the sword in the right hand: the blade leaves the fist on the side of the thumb, with an edge toward the knuckles. */
function holdSword() {
  const at = name => rest.get(name).position;
  const sword = parts[1][1].positions;
  const weapon = split(bind.get('weapon'));
  const heights = sword.filter((_, i) => i % 3 === 1);
  const [low, high] = [Math.min(...heights) / centimeter, Math.max(...heights) / centimeter];
  // is close to the spike at the end of the handle, because a hand in its middle gives away the length of the blade
  const grip = new Vector3(weapon.position.x, low + (high - low) * 0.80, weapon.position.z);
  const up = at('RightIndexFingerA').clone().sub(at('RightPinkyFingerA')).normalize();
  const knuckles = at('RightMiddleFingerA').clone().sub(at('RightHand'));
  const edge = knuckles.addScaledVector(up, -knuckles.dot(up)).normalize();
  const side = new Vector3().crossVectors(edge, up);
  // turns the axes of the sword, whose blade points down and whose edges point left and right
  const from = new Matrix4().makeBasis(new Vector3(1, 0, 0), new Vector3(0, -1, 0), new Vector3(0, 0, -1));
  const to = new Matrix4().makeBasis(edge, up, side.clone().negate().multiplyScalar(-1));
  const turn = to.multiply(from.invert());
  const palm = at('RightMiddleFingerA').clone().add(at('RightRingFingerB')).add(at('RightThumbA')).divideScalar(3);
  const move = new Matrix4().makeTranslation(palm.x, palm.y, palm.z).multiply(turn).multiply(new Matrix4().makeTranslation(-grip.x, -grip.y, -grip.z));
  return bind.get('RightHand').clone().invert().multiply(move).multiply(bind.get('weapon'));
}

const swordInHand = holdSword();

function readLibrary(file) {
  const bytes = fs.readFileSync(file);
  const length = bytes.readUInt32LE(12);
  const json = JSON.parse(bytes.subarray(20, 20 + length));
  const data = bytes.subarray(28 + length);
  const read = index => {
    const accessor = json.accessors[index];
    const view = json.bufferViews[accessor.bufferView];
    const size = { SCALAR: 1, VEC3: 3, VEC4: 4, MAT4: 16 }[accessor.type];
    const start = data.byteOffset + (view.byteOffset ?? 0) + (accessor.byteOffset ?? 0);
    return { size, values: new Float32Array(data.buffer.slice(start, start + accessor.count * size * 4)) };
  };
  const parent = [];
  json.nodes.forEach((node, i) => node.children?.forEach(child => { parent[child] = i; }));
  const pose = sample => {
    const world = [];
    const place = i => world[i] ??= (() => {
      const node = json.nodes[i];
      const local = new Matrix4().compose(
        new Vector3(...(sample?.translation[i] ?? node.translation ?? [0, 0, 0])),
        new Quaternion(...(sample?.rotation[i] ?? node.rotation ?? [0, 0, 0, 1])), new Vector3(...(node.scale ?? [1, 1, 1])));
      return parent[i] === undefined ? local : place(parent[i]).clone().multiply(local);
    })();
    json.nodes.forEach((_, i) => place(i));
    return new Map(json.nodes.map((node, i) => [node.name, split(world[i])]));
  };
  const skin = json.skins[0];
  const inverse = read(skin.inverseBindMatrices).values;
  const tied = new Map(skin.joints.map((joint, i) => [json.nodes[joint].name, split(new Matrix4().fromArray(inverse, i * 16).invert())]));
  return {
    rest: tied,
    play(name) {
      const animation = json.animations.find(item => item.name === name);
      const channels = animation.channels.map(channel => ({
        ...channel.target, times: read(animation.samplers[channel.sampler].input).values, output: read(animation.samplers[channel.sampler].output)
      }));
      const duration = Math.max(...channels.map(channel => channel.times.at(-1)));
      const count = Math.round(duration * framesPerSecond) + 1;
      return Array.from({ length: count }, (_, frame) => {
        const time = Math.min(duration, frame / framesPerSecond);
        const sample = { translation: {}, rotation: {} };
        for (const { node, path: kind, times, output } of channels.filter(channel => channel.path !== 'scale')) {
          const next = Math.max(0, times.findIndex(value => value >= time - 1e-5));
          const previous = Math.max(0, next - 1);
          const amount = next === previous ? 0 : Math.min(1, (time - times[previous]) / (times[next] - times[previous]));
          const at = i => [...output.values.subarray(i * output.size, (i + 1) * output.size)];
          sample[kind][node] = kind === 'rotation'
            ? new Quaternion(...at(previous)).slerp(new Quaternion(...at(next)), amount).toArray()
            : at(previous).map((value, i) => value + (at(next)[i] - value) * amount);
        }
        return pose(sample);
      });
    }
  };
}

/** Gives the world pose of the knight that shows a pose of a library. */
function transfer(source, column, pose, isCalm) {
  const world = new Map();
  const turns = new Map();
  for (const pair of pairs) {
    const [name, next] = [pair[0], pair[3]];
    const from = source.rest.get(pair[column]);
    const now = pose.get(pair[column]);
    const turn = now.rotation.clone().multiply(from.rotation.clone().invert());
    const align = new Quaternion();
    if (next) {
      // starts from the same direction, because the arms and legs of the two bodies are not spread as wide
      const own = rest.get(next).position.clone().sub(rest.get(name).position).normalize();
      const other = source.rest.get(pairs.find(item => item[0] === next)[column]).position.clone().sub(from.position).normalize();
      align.setFromUnitVectors(own, other);
    }
    turns.set(name, turn);
    world.set(name, turn.clone().multiply(align).multiply(rest.get(name).rotation));
  }

  const hips = [source.rest.get(pairs[0][column]).position, pose.get(pairs[0][column]).position];
  const ratio = rest.get('CenterRoot').position.y / hips[0].y;
  const place = rest.get('CenterRoot').position.clone().add(hips[1].clone().sub(hips[0]).multiplyScalar(ratio));
  const matrices = new Map();
  names.forEach((name, i) => {
    const parent = names[parents[i]];
    if (name === 'weapon') {
      return;
    }
    // keeps the flask inside the chest
    const local = bind.get(parent)?.clone().invert().multiply(bind.get(name)) ?? bind.get(name).clone();
    const matrix = matrices.has(parent) ? matrices.get(parent).clone().multiply(local) : local;
    const { position, rotation } = split(matrix);
    let turn = world.get(name) ?? rotation;
    if (/Cloth_01/.test(name)) {
      // lifts the cloth with the leg that is the farthest on its side, so that no knee comes through
      const isFront = name.startsWith('Front');
      const angles = ['LeftHip', 'RightHip'].map(hip => {
        const leg = new Vector3(0, -1, 0).applyQuaternion(turns.get(hip)).applyQuaternion(turns.get('CenterRoot').clone().invert());
        return Math.atan2(leg.z, -leg.y);
      });
      const angle = isFront ? Math.min(1.5, Math.max(0, ...angles)) : Math.max(-1.2, Math.min(0, ...angles));
      const lift = new Quaternion().setFromAxisAngle(new Vector3(1, 0, 0), -angle * 0.9);
      turn = turns.get('CenterRoot').clone().multiply(lift).multiply(rest.get(name).rotation);
    }
    matrices.set(name, new Matrix4().compose(name === 'CenterRoot' ? place : position, turn, new Vector3(1, 1, 1)));
  });
  matrices.set('weapon', isCalm ? matrices.get('CenterSpineB').clone().multiply(swordOnBack) : matrices.get('RightHand').clone().multiply(swordInHand));
  return matrices;
}

/** Reads a move that was made for the knight, with the sword on his back. */
function readOwn(file) {
  const own = readFbx(file);
  const found = findBones(own);
  const mixer = new THREE.AnimationMixer(own);
  const [clip] = own.animations;
  mixer.clipAction(clip).play();
  return Array.from({ length: Math.round(clip.duration * framesPerSecond) }, (_, frame) => {
    mixer.setTime(frame / framesPerSecond);
    own.updateMatrixWorld(true);
    const pose = new Map(names.filter(name => name !== 'Flask').map(name => [name, found.get(name).matrixWorld.clone()]));
    return hideFlask(pose);
  });
}

function hideFlask(pose) {
  return pose.set('Flask', pose.get('CenterSpineB').clone().multiply(bind.get('CenterSpineB').clone().invert()).multiply(bind.get('Flask')));
}

/** Turns a bone and all that hangs on it around its own place. */
function turnBone(pose, bone, turn) {
  const { x, y, z } = split(pose.get(bone)).position;
  const around = new Matrix4().makeTranslation(x, y, z).multiply(new Matrix4().makeRotationFromQuaternion(turn)).multiply(new Matrix4().makeTranslation(-x, -y, -z));
  names.forEach((_, i) => {
    let parent = i;
    while (parent >= 0 && names[parent] !== bone) {
      parent = parents[parent];
    }
    if (parent >= 0) {
      pose.get(names[i]).premultiply(around);
    }
  });
}

/** Makes the move that the libraries do not have: the left hand lifts a flask to the mouth, and the head goes back. */
function drink(stand, fist) {
  const at = (pose, name) => split(pose.get(name)).position;
  const smooth = (from, to, time) => {
    const amount = Math.min(1, Math.max(0, (time - from) / (to - from)));
    return amount * amount * (3 - 2 * amount);
  };
  return Array.from({ length: 40 }, (_, frame) => {
    const pose = new Map([...stand].map(([name, matrix]) => [name, matrix.clone()]));
    const time = frame / framesPerSecond;
    const lift = smooth(0.08, 0.42, time) * smooth(1.28, 0.95, time);
    const tip = smooth(0.38, 0.62, time) * smooth(1.05, 0.88, time);
    turnBone(pose, 'CenterNeck', new Quaternion().setFromAxisAngle(new Vector3(1, 0, 0), -0.16 * tip));
    turnBone(pose, 'CenterHead', new Quaternion().setFromAxisAngle(new Vector3(1, 0, 0), -0.26 * tip));

    // closes the hand around the neck of the flask, as it is closed in a run
    for (const name of names.filter(name => /^Left(Thumb|.*Finger)/.test(name))) {
      const parent = names[parents[names.indexOf(name)]];
      pose.set(name, pose.get(parent).clone().multiply(fist.get(parent).clone().invert()).multiply(fist.get(name)));
    }

    const mouth = new Vector3(0, 2, 15).applyMatrix4(new Matrix4().makeRotationFromQuaternion(split(pose.get('CenterHead')).rotation.multiply(rest.get('CenterHead').rotation.clone().invert())))
      .add(at(pose, 'CenterHead'));
    // holds the flask upright on its way, and points its neck down into the mouth at the end
    const axis = new Vector3(0, 1, -0.25).normalize().lerp(new Vector3(0, -0.42, -0.9), tip).normalize();
    const grip = mouth.clone().addScaledVector(axis, -10).add(new Vector3(2 * (1 - tip), -5 * (1 - tip), 5 * (1 - tip)));
    const fingers = new Vector3(-1, 0, 0);
    const wrist = grip.clone().addScaledVector(fingers, -8).addScaledVector(fingers.clone().cross(axis), 3);
    const start = at(pose, 'LeftHand');
    // goes a little forward on its way, so that the hand does not cut the breast plate
    const goal = start.clone().lerp(wrist, lift).add(new Vector3(0, 0, 14 * Math.sin(Math.PI * lift)));

    const [shoulder, elbow] = [at(pose, 'LeftShoulder'), at(pose, 'LeftElbow')];
    const [upper, lower] = [elbow.distanceTo(shoulder), start.distanceTo(elbow)];
    const way = goal.clone().sub(shoulder);
    const reach = Math.min(way.length(), (upper + lower) * 0.995);
    way.normalize();
    const along = (upper * upper - lower * lower + reach * reach) / (2 * reach);
    const side = elbow.clone().sub(shoulder).normalize().lerp(new Vector3(0.75, -0.65, 0.1), lift);
    side.addScaledVector(way, -side.dot(way)).normalize();
    const bend = shoulder.clone().addScaledVector(way, along).addScaledVector(side, Math.sqrt(Math.max(0, upper * upper - along * along)));
    turnBone(pose, 'LeftShoulder', new Quaternion().setFromUnitVectors(elbow.clone().sub(shoulder).normalize(), bend.clone().sub(shoulder).normalize()));
    const [newElbow, newHand] = [at(pose, 'LeftElbow'), at(pose, 'LeftHand')];
    turnBone(pose, 'LeftElbow', new Quaternion().setFromUnitVectors(newHand.sub(newElbow).normalize(), goal.clone().sub(newElbow).normalize()));

    // turns the hand, whose thumb is on the side of the neck of the flask
    const toBasis = (first, second) => {
      const x = first.clone().normalize();
      const y = second.clone().addScaledVector(x, -second.dot(x)).normalize();
      return new Quaternion().setFromRotationMatrix(new Matrix4().makeBasis(x, y, x.clone().cross(y)));
    };
    const now = toBasis(at(rest2, 'LeftMiddleFingerA').sub(at(rest2, 'LeftHand')), at(rest2, 'LeftIndexFingerA').sub(at(rest2, 'LeftPinkyFingerA')));
    const hand = split(pose.get('LeftHand')).rotation;
    const current = hand.clone().multiply(rest.get('LeftHand').rotation.clone().invert()).multiply(now);
    const wanted = current.clone().slerp(toBasis(fingers, axis), lift);
    turnBone(pose, 'LeftHand', wanted.clone().multiply(current.clone().invert()));

    if (time > 0.13 && time < 1.23) {
      const place = at(pose, 'LeftHand').add(new Vector3(8, 0, -3).applyQuaternion(wanted));
      const up = new Quaternion().setFromUnitVectors(new Vector3(0, 1, 0), new Vector3(0, 1, 0).applyQuaternion(wanted));
      pose.set('Flask', new Matrix4().compose(place, up, new Vector3(1, 1, 1)));
    } else {
      hideFlask(pose);
    }
    return pose;
  });
}

/** Goes from one pose to another. Each bone turns around its own place, so that no arm gets shorter on the way. */
function mix(from, to, amount) {
  const pose = new Map();
  const waiting = names.map((_, i) => i);
  while (waiting.length > 0) {
    const i = waiting.shift();
    const parent = names[parents[i]];
    if (parent && !pose.has(parent)) {
      waiting.push(i);
      continue;
    }
    const [a, b] = [from, to].map(side => split(parent ? side.get(parent).clone().invert().multiply(side.get(names[i])) : side.get(names[i])));
    const local = new Matrix4().compose(a.position.lerp(b.position, amount), a.rotation.slerp(b.rotation, amount), new Vector3(1, 1, 1));
    pose.set(names[i], parent ? pose.get(parent).clone().multiply(local) : local);
  }
  return pose;
}

const place = (pose, name) => split(pose.get(name)).position;
const around = (axis, angle) => new Quaternion().setFromAxisAngle(new Vector3(...axis), angle);

/** Changes a copy of a pose with a list of turns: the bone, the axis and the angle. */
function bendBody(pose, turns, move = [0, 0, 0]) {
  const copy = new Map([...pose].map(([name, matrix]) => [name, matrix.clone()]));
  turns.forEach(([bone, axis, angle]) => turnBone(copy, bone, around(axis, angle)));
  const shift = new Matrix4().makeTranslation(...move);
  copy.forEach(matrix => matrix.premultiply(shift));
  return copy;
}

/** Brings a hand to a place, with the elbow on the side of a hint. */
function reach(pose, side, goal, hint) {
  const [shoulder, elbow, hand] = ['Shoulder', 'Elbow', 'Hand'].map(joint => place(pose, side + joint));
  const [upper, lower] = [elbow.distanceTo(shoulder), hand.distanceTo(elbow)];
  const way = new Vector3(...goal).sub(shoulder);
  const length = Math.min(way.length(), (upper + lower) * 0.99);
  way.normalize();
  const along = (upper * upper - lower * lower + length * length) / (2 * length);
  const aside = new Vector3(...hint);
  aside.addScaledVector(way, -aside.dot(way)).normalize();
  const bend = shoulder.clone().addScaledVector(way, along).addScaledVector(aside, Math.sqrt(Math.max(0, upper * upper - along * along)));
  const end = shoulder.clone().addScaledVector(way, length);
  turnBone(pose, `${side}Shoulder`, new Quaternion().setFromUnitVectors(elbow.clone().sub(shoulder).normalize(), bend.clone().sub(shoulder).normalize()));
  const now = place(pose, `${side}Hand`).sub(place(pose, `${side}Elbow`)).normalize();
  turnBone(pose, `${side}Elbow`, new Quaternion().setFromUnitVectors(now, end.sub(place(pose, `${side}Elbow`)).normalize()));
}

/** Turns the right hand until the blade points along a way. */
function pointBlade(pose, way) {
  // is the way of the blade in its own file, where it hangs down
  const own = split(bind.get('weapon')).rotation.invert();
  const now = new Vector3(0, -1, 0).applyQuaternion(own).applyQuaternion(split(pose.get('RightHand').clone().multiply(swordInHand)).rotation);
  turnBone(pose, 'RightHand', new Quaternion().setFromUnitVectors(now.normalize(), new Vector3(...way).normalize()));
  pose.set('weapon', pose.get('RightHand').clone().multiply(swordInHand));
}

/** Brings the grip of the sword to a place, with the blade along a way. The hand is beside the grip, so it comes closer in a few steps. */
function holdBlade(pose, goal, way, hint) {
  const corners = parts.find(([name]) => name === 'Sword')[1].positions;
  const heights = corners.filter((_, i) => i % 3 === 1);
  const tip = heights.indexOf(Math.min(...heights)) * 3;
  const reachOfBlade = 1.25;
  const grip = new Vector3(corners[tip], corners[tip + 1] + reachOfBlade, corners[tip + 2]).divideScalar(centimeter).applyMatrix4(bind.get('weapon').clone().invert());
  const hand = new Vector3(...goal);
  for (let i = 0; i < 8; i++) {
    reach(pose, 'Right', hand.toArray(), hint);
    pointBlade(pose, way);
    hand.add(new Vector3(...goal).sub(grip.clone().applyMatrix4(pose.get('weapon'))));
  }
}

/** Shows a list of poses one after the other, each one at its time. */
function playPoses(list) {
  const last = list.at(-1)[0];
  return Array.from({ length: Math.round(last * framesPerSecond) + 1 }, (_, frame) => {
    const time = frame / framesPerSecond;
    const next = Math.max(1, list.findIndex(([at]) => at >= time - 1e-6));
    const [[from, a], [to, b]] = [list[next - 1], list[next]];
    const amount = Math.min(1, (time - from) / (to - from));
    const pose = mix(a, b, amount * amount * (3 - 2 * amount));
    // keeps the body over the ground, where a straight way between two poses goes through it
    const least = Math.min(...names.filter(name => !/weapon|Cloth|Flask/.test(name)).map(name => place(pose, name).y));
    return hideFlask(least < 6 ? bendBody(pose, [], [0, 6 - least, 0]) : pose);
  });
}

/**
 * Makes the stab that goes through a foe: the blade goes into the middle of his body up to its guard, and out again.
 * The game brings the knight closer for the thrust, and takes him back with the blade.
 */
function stabThrough(ready, lunge) {
  const wind = bendBody(ready, [['CenterSpineA', [0, 1, 0], -0.45], ['CenterHead', [0, 1, 0], 0.4]], [0, -3, 4]);
  holdBlade(wind, [-30, 116, 2], [0.2, 0, 1], [-0.6, -0.2, -1]);
  reach(wind, 'Left', [14, 128, 44], [0.6, -1, 0]);

  const strike = lean => {
    const pose = bendBody(lunge, [['CenterSpineA', [1, 0, 0], lean], ['CenterHead', [1, 0, 0], -lean]]);
    holdBlade(pose, [0, 114, 62], [0, 0.04, 1], [-0.7, -1, 0]);
    // pushes with the other hand on the end of the handle
    reach(pose, 'Left', [7, 112, 42], [0.8, -1, 0]);
    return pose;
  };
  const [hit, hold] = [strike(0.05), strike(0.2)];
  const out = bendBody(ready, [['CenterSpineA', [0, 1, 0], -0.55], ['CenterHead', [0, 1, 0], 0.5]], [0, -4, -4]);
  holdBlade(out, [-26, 112, -2], [0.17, 0.02, 1], [-0.6, -0.2, -1]);
  reach(out, 'Left', [16, 126, 44], [0.6, -1, 0]);
  return playPoses([[0, ready], [0.3, wind], [0.43, hit], [1.1, hold], [1.32, out], [1.55, out], [2.1, ready]]);
}

/** Makes the other half: the foe who takes the blade from behind or from the front, and stands up again or falls. */
function takeStab(ready, stand, kneel, isBehind, isFatal) {
  // hangs both arms down, with the hands a little open to the sides
  const loose = (pose, spread, front) => {
    for (const [side, sign] of [['Left', 1], ['Right', -1]]) {
      const shoulder = place(pose, `${side}Shoulder`);
      reach(pose, side, [shoulder.x + sign * spread, shoulder.y - 46, shoulder.z + front], [sign, 0, -0.6]);
    }
    pose.set('weapon', pose.get('RightHand').clone().multiply(swordInHand));
    return pose;
  };
  const bent = (spine, head, forward, low) => bendBody(ready, [
    ['CenterSpineA', [1, 0, 0], spine * 0.5], ['CenterSpineB', [1, 0, 0], spine * 0.5], ['CenterNeck', [1, 0, 0], head * 0.4], ['CenterHead', [1, 0, 0], head * 0.6]
    // brings the chest in front of the blade, because the body stands a little beside its feet
  ], [-8, low, forward]);
  // throws the chest out when the blade comes from behind, and folds over it when it comes from the front
  const hit = isBehind ? loose(bent(-0.8, -0.75, 9, -2), 40, -18) : loose(bent(0.6, 0.35, -6, -4), 20, 22);
  const hold = isBehind ? loose(bent(-0.6, -0.45, 10, -5), 32, -12) : loose(bent(0.72, 0.5, -5, -7), 14, 20);
  const free = isBehind ? loose(bent(0.55, 0.55, 16, -7), 16, 14) : loose(bent(0.35, 0.3, -14, -7), 24, 14);
  const list = [[0, ready], [0.38, ready], [0.52, hit], [1.1, hold], [1.36, free]];
  if (!isFatal) {
    return playPoses([...list, [2.2, ready]]);
  }
  const knees = loose(bendBody(kneel, [['CenterSpineA', [1, 0, 0], 0.15], ['CenterHead', [1, 0, 0], 0.5]], [0, 0, isBehind ? 14 : -14]), 18, 8);
  // lays the standing body down on its face, with the head to one side and an arm ahead
  const down = bendBody(stand, [['CenterHead', [0, 1, 0], 0.9], ['LeftHip', [0, 0, 1], 0.12], ['RightHip', [0, 0, 1], -0.16]]);
  reach(down, 'Left', [44, 178, 4], [1, 0, 0]);
  reach(down, 'Right', [-46, 100, 6], [-1, 0, 0]);
  const hips = place(down, 'CenterRoot');
  const fall = new Matrix4().makeTranslation(0, 17, isBehind ? 62 : 40).multiply(new Matrix4().makeRotationX(Math.PI / 2)).multiply(new Matrix4().makeTranslation(0, -hips.y, -hips.z));
  down.forEach(matrix => matrix.premultiply(fall));
  // lays the blade down beside the body
  pointBlade(down, [-0.45, 0, 1]);
  return playPoses([...list, [1.85, knees], [2.05, knees], [2.6, down], [2.7, down]]);
}

/** Takes the steps out of a strike, so that the game moves the knight itself and always knows where he stands. */
function takeTravel(frames) {
  const start = rest.get('CenterRoot').position.z;
  return frames.map(matrices => {
    const travel = matrices.get('CenterRoot').elements[14] - start;
    const back = new Matrix4().makeTranslation(0, 0, -travel);
    matrices.forEach(matrix => matrix.premultiply(back));
    return travel * centimeter;
  });
}

const libraries = new Map([[library1, [readLibrary(library1), 1]], [library2, [readLibrary(library2), 2]]]);
const idle = readOwn('he00_normal_idle.fbx');
const swordOnBack = idle[0].get('CenterSpineB').clone().invert().multiply(idle[0].get('weapon'));
const rest2 = new Map([...rest].map(([name, { position, rotation }]) => [name, new Matrix4().compose(position, rotation, new Vector3(1, 1, 1))]));
const show = (file, original, frame, isCalm) => {
  const [library, column] = libraries.get(file);
  return hideFlask(transfer(library, column, library.play(original)[frame], isCalm));
};
const ready = show(library1, 'Sword_Idle', 0);
const takeStabs = (name, isBehind) => [[name, false], [`${name}Fall`, true]]
  .map(([clip, isFatal]) => [clip, takeStab(ready, idle[0], show(library1, 'Fixing_Kneeling', 40), isBehind, isFatal)]);
const clips = [
  ['Idle', idle],
  ['Stab', stabThrough(ready, show(library1, 'Punch_Cross', 10))],
  ...takeStabs('Stabbed', true),
  ...takeStabs('Pierced', false),
  ['Drink', drink(idle[0], transfer(libraries.get(library1)[0], 1, libraries.get(library1)[0].play('Jog_Fwd_Loop')[0], true))],
  ['Run', readOwn('he03_run.fbx')],
  ...moves.map(([name, file, original, isCalm, first, last]) => {
    const [library, column] = libraries.get(file);
    const frames = library.play(original).slice(first, last).map(pose => transfer(library, column, pose, isCalm));
    // goes back the same way, because a part of a move does not end where it begins
    return [name, name === 'Kneel' ? [...frames, ...frames.slice(1, -1).reverse()] : frames];
  })
];

// writes the file: one block of numbers, and the text that describes it
const travels = new Map(clips.filter(([name]) => /^(Slash|Heavy|Thrust)/.test(name)).map(([name, frames]) => [name, takeTravel(frames)]));
const chunks = [];
const json = { asset: { version: '2.0', generator: 'build_knight.mjs' }, scene: 0, bufferViews: [], accessors: [], animations: [] };
let size = 0;
function store(array, type, componentType, bounds) {
  const bytes = Buffer.from(array.buffer);
  json.bufferViews.push({ buffer: 0, byteOffset: size, byteLength: bytes.length });
  chunks.push(bytes, Buffer.alloc(-bytes.length & 3));
  size += bytes.length + (-bytes.length & 3);
  const count = array.length / { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4, MAT4: 16 }[type];
  json.accessors.push({ bufferView: json.bufferViews.length - 1, componentType, count, type, ...bounds });
  return json.accessors.length - 1;
}
const floats = (values, type, bounds) => store(new Float32Array(values), type, 5126, bounds);

function toLocals(matrices) {
  return names.map((name, i) => {
    const parent = matrices.get(names[parents[i]]);
    const { position, rotation } = split(parent ? parent.clone().invert().multiply(matrices.get(name)) : matrices.get(name));
    return { position: position.multiplyScalar(centimeter).toArray(), rotation: rotation.toArray() };
  });
}

const restLocals = toLocals(bind);
json.nodes = names.map((name, i) => {
  const children = names.map((_, k) => k).filter(k => parents[k] === i);
  return { name, translation: restLocals[i].position, rotation: restLocals[i].rotation, ...(children.length > 0 && { children }) };
});
json.skins = [{
  joints: names.map((_, i) => i),
  inverseBindMatrices: floats(names.flatMap(name => {
    const { position, rotation } = split(bind.get(name));
    return new Matrix4().compose(position.multiplyScalar(centimeter), rotation, new Vector3(1, 1, 1)).invert().toArray();
  }), 'MAT4')
}];
json.materials = parts.map(([name]) => ({ name }));
json.meshes = parts.map(([name, part], i) => {
  const axes = [0, 1, 2].map(axis => part.positions.filter((_, k) => k % 3 === axis));
  const bounds = { min: axes.map(axis => Math.min(...axis)), max: axes.map(axis => Math.max(...axis)) };
  return {
    name,
    primitives: [{
      attributes: {
        POSITION: floats(part.positions, 'VEC3', bounds), NORMAL: floats(part.normals, 'VEC3'), TEXCOORD_0: floats(part.coordinates, 'VEC2'),
        JOINTS_0: store(new Uint8Array(part.joints), 'VEC4', 5121), WEIGHTS_0: floats(part.weights, 'VEC4')
      },
      indices: store(new Uint16Array(part.indices), 'SCALAR', 5123),
      material: i
    }]
  };
});
json.nodes.push(...parts.map(([name], i) => ({ name, mesh: i, skin: 0 })), { name: 'Travel' });
json.scenes = [{ nodes: [...names.map((_, i) => i).filter(i => parents[i] < 0), ...Array.from({ length: parts.length + 1 }, (_, i) => names.length + i)] }];

for (const [name, frames] of clips) {
  const locals = frames.map(toLocals);
  const times = floats(frames.map((_, i) => i / framesPerSecond), 'SCALAR', { min: [0], max: [(frames.length - 1) / framesPerSecond] });
  const animation = { name, samplers: [], channels: [] };
  names.forEach((bone, node) => {
    for (const [kind, type] of [['position', 'VEC3'], ['rotation', 'VEC4']]) {
      const values = locals.map(frame => frame[node][kind]);
      const isMoving = values.some(value => value.some((number, i) => Math.abs(number - restLocals[node][kind][i]) > 1e-5));
      if (isMoving) {
        animation.samplers.push({ input: times, output: floats(values.flat(), type) });
        animation.channels.push({ sampler: animation.samplers.length - 1, target: { node, path: kind === 'position' ? 'translation' : 'rotation' } });
      }
    }
  });
  if (travels.has(name)) {
    animation.samplers.push({ input: times, output: floats(travels.get(name).flatMap(travel => [0, 0, travel]), 'VEC3') });
    animation.channels.push({ sampler: animation.samplers.length - 1, target: { node: names.length + parts.length, path: 'translation' } });
  }
  json.animations.push(animation);
  console.log(name, frames.length, 'frames');
}

json.buffers = [{ byteLength: size }];
const text = Buffer.from(JSON.stringify(json));
const padded = Buffer.concat([text, Buffer.alloc(-text.length & 3, ' ')]);
const header = Buffer.alloc(20);
[0x46546C67, 2, 28 + padded.length + size, padded.length, 0x4E4F534A].forEach((value, i) => header.writeUInt32LE(value, i * 4));
const middle = Buffer.alloc(8);
middle.writeUInt32LE(size, 0);
middle.writeUInt32LE(0x004E4942, 4);
fs.writeFileSync(target, Buffer.concat([header, padded, middle, ...chunks]));
console.log(target, parts.map(([name, part]) => `${name}: ${part.positions.length / 3} vertices, ${part.indices.length / 3} triangles`).join(', '));
