// Gives the werewolf his moves. His steps come from the knight, on top of his own low stance, and his attacks are made here from poses.
// The result is in git, so this script only runs again to change a move:
//   npm install --prefix <packages> @gltf-transform/core@4 @gltf-transform/extensions@4 three@0.180.0 sharp
//   node fallen-keep/scripts/build_werewolf.mjs <packages> <original .glb>

import fs from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, source] = process.argv.slice(2);
const folder = path.resolve(packages);
const require = createRequire(path.join(folder, 'package.json'));
const load = id => import(pathToFileURL(require.resolve(id)));
const { Document, NodeIO } = await load('@gltf-transform/core');
const { ALL_EXTENSIONS } = await load('@gltf-transform/extensions');
const { Matrix4, Quaternion, Vector3 } = await import(pathToFileURL(path.join(folder, 'node_modules/three/build/three.module.js')));
const sharp = require('sharp');
const assets = path.join(import.meta.dirname, '../src/FallenKeep/Assets');

const FRAME = 1 / 30;
// is the height of his back in meters, in his low stance
const HEIGHT = 1.95;
const [ACROSS, UP] = [new Vector3(1, 0, 0), new Vector3(0, 1, 0)];

const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const original = (await io.read(source)).getRoot();
const bodyNode = original.listNodes().find(node => node.getMesh());
const [primitive] = bodyNode.getMesh().listPrimitives();
const skin = bodyNode.getSkin();
const joints = skin.listJoints();
const names = joints.map(joint => joint.getName().replace('mixamorig:', '').replace(/_0\d+$/, ''));
const parents = joints.map(joint => joints.indexOf(joint.getParentNode()));
const inverse = joints.map((_, i) => new Matrix4().fromArray(skin.getInverseBindMatrices().getElement(i, [])));

const split = matrix => {
  const [position, rotation, scale] = [new Vector3(), new Quaternion(), new Vector3()];
  matrix.decompose(position, rotation, scale);
  return { position, rotation };
};
const position = primitive.getAttribute('POSITION');
const [low, high] = [position.getMin([]), position.getMax([])];
const size = HEIGHT / (high[1] - low[1]);
const toGame = new Matrix4().makeScale(size, size, size).multiply(new Matrix4().makeTranslation(0, -low[1], 0));
const rest = inverse.map(matrix => {
  const { position: place, rotation } = split(matrix.clone().invert());
  return { position: place.applyMatrix4(toGame), rotation };
});
const indexOf = name => names.indexOf(name);
// gives the tail a bone of its own, because the file ties it to the legs
names.push('Tail');
parents.push(names.indexOf('Hips'));
rest.push({ position: new Vector3(0, 0.08, -0.14).applyMatrix4(toGame), rotation: new Quaternion() });
const children = names.map((_, i) => names.map((_, k) => k).filter(k => { for (let p = k; p >= 0; p = parents[p]) { if (p === i) { return true; } } return false; }));

// a pose holds how far each bone has turned from the stance of the file, and how far the hips have moved
const still = { turns: names.map(() => new Quaternion()), move: new Vector3() };

/** Turns a bone with all that hangs on it, around an axis of the game. */
function turn(pose, name, axis, angle) {
  return apply(pose, name, new Quaternion().setFromAxisAngle(axis, angle));
}

function apply(pose, name, rotation) {
  const turns = [...pose.turns];
  children[indexOf(name)].forEach(i => { turns[i] = rotation.clone().multiply(turns[i]); });
  return { turns, move: pose.move };
}

/** Points a bone to a place around him, such as an arm to the front. */
function aim(pose, name, next, way) {
  const own = rest[indexOf(next)].position.clone().sub(rest[indexOf(name)].position).normalize().applyQuaternion(pose.turns[indexOf(name)]);
  return apply(pose, name, new Quaternion().setFromUnitVectors(own, new Vector3(...way).normalize()));
}

const arm = (pose, side, upper, fore) => aim(aim(pose, `${side}Arm`, `${side}ForeArm`, upper), `${side}ForeArm`, `${side}Hand`, fore);
const leg = (pose, side, upper, lower) => aim(aim(pose, `${side}UpLeg`, `${side}Leg`, upper), `${side}Leg`, `${side}Foot`, lower);
const shift = (pose, x, y, z) => ({ turns: pose.turns, move: pose.move.clone().add(new Vector3(x, y, z)) });
const both = (pose, change) => ['Left', 'Right'].reduce((sum, side) => change(sum, side, side === 'Left' ? 1 : -1), pose);

/** Bends the back forward, and lifts the head again, so that he goes on looking at the knight. */
function bow(pose, angle, look = 0.8) {
  const bent = ['Spine', 'Spine1', 'Spine2'].reduce((sum, name) => turn(sum, name, ACROSS, angle / 3), pose);
  return turn(turn(bent, 'Neck', ACROSS, -angle * look / 2), 'Head', ACROSS, -angle * look / 2);
}

/** Turns the chest to a side, and keeps the head to the front. */
function twist(pose, angle) {
  const turned = ['Spine', 'Spine1', 'Spine2'].reduce((sum, name) => turn(sum, name, UP, angle / 3), pose);
  return turn(turned, 'Neck', UP, -angle * 0.7);
}

/** Lets the tail swing twice as slowly as the steps. */
const sway = (pose, share, width) => turn(turn(pose, 'Tail', UP, Math.sin(share * Math.PI * 2) * width), 'Tail', ACROSS, Math.cos(share * Math.PI * 4) * width * 0.3);

const mix = (a, b, share) => ({ turns: a.turns.map((value, i) => value.clone().slerp(b.turns[i], share)), move: a.move.clone().lerp(b.move, share) });
const ease = value => { const share = Math.min(1, Math.max(0, value)); return share * share * (3 - 2 * share); };
const chain = keys => time => {
  const next = keys.findIndex(([at]) => at >= time);
  return next <= 0 ? (next === 0 ? keys[0][1] : keys.at(-1)[1]) : mix(keys[next - 1][1], keys[next][1], ease((time - keys[next - 1][0]) / (keys[next][0] - keys[next - 1][0])));
};

/** Places the bones of a pose. */
function getWorld(pose) {
  const world = [];
  const place = i => world[i] ??= parents[i] < 0
    ? { position: rest[i].position.clone().add(pose.move), rotation: rest[i].rotation.clone() }
    : { position: place(parents[i]).position.clone().add(rest[i].position.clone().sub(rest[parents[i]].position).applyQuaternion(pose.turns[parents[i]])), rotation: pose.turns[i].clone().multiply(rest[i].rotation) };
  names.forEach((_, i) => place(i));
  return world;
}

// is how far the lowest bone of a foot is over the ground in his stance
const soles = ['Left', 'Right'].flatMap(side => [`${side}Foot`, `${side}ToeBase`]).map(name => ({ i: indexOf(name), height: rest[indexOf(name)].position.y }));

/** Puts the lower foot on the ground. */
function plant(pose) {
  const world = getWorld(pose);
  return shift(pose, 0, -Math.min(...soles.map(({ i, height }) => world[i].position.y - height)), 0);
}

// reads the steps of the knight
const knight = (await io.read(path.join(assets, 'Knight/knight.glb'))).getRoot();
const clips = new Map(knight.listAnimations().map(animation => [animation.getName(), animation]));

function readKnight(clip, time) {
  const values = new Map(clips.get(clip).listChannels().map(channel => {
    const sampler = channel.getSampler();
    const times = sampler.getInput().getArray();
    const at = Math.max(0, times.findLastIndex(value => value <= time));
    const next = Math.min(times.length - 1, at + 1);
    const share = next === at ? 0 : (time - times[at]) / (times[next] - times[at]);
    const [a, b] = [at, next].map(i => sampler.getOutput().getElement(i, []));
    return [`${channel.getTargetNode().getName()} ${channel.getTargetPath()}`, a.length === 4 ? new Quaternion(...a).slerp(new Quaternion(...b), share).toArray() : a];
  }));
  const world = new Map();
  const place = node => {
    if (!world.has(node)) {
      const own = new Quaternion(...(values.get(`${node.getName()} rotation`) ?? node.getRotation()));
      world.set(node, node.getParentNode() ? place(node.getParentNode()).clone().multiply(own) : own);
    }
    return world.get(node);
  };
  return new Map(knight.listSkins()[0].listJoints().map(joint => [joint.getName(), place(joint)]));
}

const stance = readKnight('Idle', 0);
const pairs = [['CenterRoot', 'Hips', 0.6], ['CenterSpineB', 'Spine2', 0.5], ...['Left', 'Right'].flatMap(side => [
  [`${side}Hip`, `${side}UpLeg`, 1], [`${side}Knee`, `${side}Leg`, 1], [`${side}Foot`, `${side}Foot`, 1], [`${side}Shoulder`, `${side}Arm`, 0.6], [`${side}Elbow`, `${side}ForeArm`, 0.6]])];

/** Adds the steps of the knight to a pose of the werewolf. */
function step(clip, time, base, strength) {
  const world = readKnight(clip, time);
  const turns = [...base.turns];
  const own = new Map(pairs.map(([from, to, share]) => [indexOf(to), new Quaternion().slerp(world.get(from).clone().multiply(stance.get(from).clone().invert()), share * strength)]));
  names.forEach((_, i) => {
    let bone = i;
    while (bone >= 0 && !own.has(bone)) {
      bone = parents[bone];
    }
    turns[i] = bone < 0 ? base.turns[i] : own.get(bone).clone().multiply(base.turns[i]);
  });
  return plant({ turns, move: base.move });
}

// keeps the eyes on the knight, while the steps bend the back
const lookUp = pose => {
  const eyes = new Vector3(0, 0, 1).applyQuaternion(pose.turns[indexOf('Head')]);
  const angle = Math.max(0, Math.atan2(-eyes.y, eyes.z)) * 0.8;
  return turn(turn(pose, 'Neck', ACROSS, -angle / 2), 'Head', ACROSS, -angle / 2);
};

const walkBy = (clip, base, strength) => {
  const length = clips.get(clip).listChannels()[0].getSampler().getInput().getArray().at(-1);
  return [length, time => lookUp(sway(step(clip, time, base, strength), time / length, 0.22)), true];
};

const claws = both(still, (pose, side, sign) => arm(pose, side, [sign * 0.75, -0.75, 0.15], [sign * 0.15, -0.35, 1]));
const breathe = (base, length, depth) => [length, time => {
  const wave = Math.sin(time / length * Math.PI * 2);
  return both(sway(bow(base, wave * depth), time / length, 0.14), (pose, side, sign) => turn(pose, `${side}Arm`, new Vector3(0, 0, 1), sign * wave * depth * 0.8));
}, true];

/** Draws one claw back and over the shoulder, then tears down and across. */
function swipe(side) {
  const sign = side === 'Left' ? 1 : -1;
  const back = plant(arm(twist(bow(claws, -0.12), sign * 0.75), side, [sign * 0.85, 0.55, -0.25], [sign * 0.35, 0.95, 0.1]));
  const hit = plant(shift(arm(twist(bow(claws, 0.30), -sign * 0.35), side, [sign * 0.35, -0.05, 1], [-sign * 0.1, 0.02, 1]), 0, -0.06, 0.12));
  const through = plant(shift(arm(twist(bow(claws, 0.42), -sign * 0.85), side, [-sign * 0.35, -0.55, 0.8], [-sign * 0.85, -0.6, 0.4]), 0, -0.08, 0.14));
  return [0.9, chain([[0, claws], [0.24, back], [0.32, back], [0.42, hit], [0.50, through], [0.60, through], [0.9, claws]])];
}

const crouched = plant(both(bow(claws, 0.35), (pose, side, sign) => leg(arm(pose, side, [sign * 0.6, -0.5, -0.7], [sign * 0.3, -0.9, 0.1]), side, [sign * 0.55, -0.15, 0.8], [-sign * 0.1, -0.7, -0.7])));
const raised = plant(both(bow(still, -0.30), (pose, side, sign) => leg(arm(pose, side, [sign * 0.45, 0.95, 0.1], [-sign * 0.15, 0.95, 0.25]), side, [sign * 0.3, -0.95, 0.15], [0, -1, -0.15])));
const slammed = plant(shift(both(bow(still, 0.75, 0.9), (pose, side, sign) => arm(pose, side, [sign * 0.25, -0.65, 0.75], [-sign * 0.05, -0.8, 0.6])), 0, 0, 0.1));
const inAir = shift(both(bow(still, 0.30), (pose, side, sign) => leg(arm(pose, side, [sign * 0.45, 0.65, 0.65], [sign * 0.05, 0.35, 0.95]), side, [sign * 0.3, -0.75, -0.55], [0, -0.45, -0.9])), 0, 0.75, 0);
const comingDown = shift(both(bow(still, 0.55), (pose, side, sign) => leg(arm(pose, side, [sign * 0.35, 0.1, 1], [0, -0.35, 0.95]), side, [sign * 0.4, -0.6, 0.6], [0, -0.95, -0.2])), 0, 0.35, 0);
const flinch = plant(shift(both(bow(still, -0.35, 0.3), (pose, side, sign) => arm(pose, side, [sign * 0.95, -0.1, -0.2], [sign * 0.6, 0.2, 0.7])), 0, 0, -0.12));
const dazed = plant(both(bow(still, 0.65, 0.1), (pose, side, sign) => arm(pose, side, [sign * 0.35, -0.95, 0.1], [sign * 0.05, -0.95, 0.3])));
const kneeling = both(bow(still, 0.5, 0.1), (pose, side, sign) => leg(arm(pose, side, [sign * 0.4, -0.85, 0.3], [sign * 0.1, -0.7, 0.7]), side, [sign * 0.3, -0.45, 0.85], [sign * 0.05, -0.35, -0.95]));

/** Lets the whole body fall forward around the hips. */
function lay(pose, angle, height, ahead) {
  const laid = turn(pose, 'Hips', ACROSS, angle);
  return { turns: laid.turns, move: new Vector3(0, height - rest[indexOf('Hips')].position.y, ahead) };
}

// catches himself on his hands, then gives way and lies on his chest, with his head to a side
const onHands = lay(both(turn(bow(still, 0.1, 0.4), 'Tail', ACROSS, -0.7), (pose, side, sign) => leg(arm(pose, side, [sign * 0.35, 0.05, 1], [sign * 0.05, 0.1, 1]), side, [sign * 0.3, -0.75, 0.75], [sign * 0.1, -0.8, -0.6])), 0.95, 0.62, 0.2);
const spread = both(still, (pose, side, sign) => leg(pose, side, [sign * 0.28, -0.95, 0.02], [sign * 0.12, -0.98, 0.04]));
const reaching = arm(arm(spread, 'Right', [-0.55, 0.85, 0.34], [-0.1, 1, 0.12]), 'Left', [0.75, -0.5, 0.1], [0.5, 0.5, 0.2]);
const limp = turn(turn(turn(reaching, 'Neck', ACROSS, -0.5), 'Neck', UP, 0.55), 'Head', UP, 0.75);
const onChest = lay(turn(turn(limp, 'Tail', ACROSS, -1.05), 'Tail', new Vector3(0, 0, 1), 0.35), 1.42, 0.19, 0.45);
const down = plant(kneeling);
const roar = plant(both(bow(still, -0.45, 0.2), (pose, side, sign) => arm(pose, side, [sign * 0.9, -0.35, -0.3], [sign * 0.6, -0.5, 0.6])));

const moves = {
  Idle: breathe(still, 3, 0.05),
  Ready: breathe(claws, 1.6, 0.08),
  Walk: walkBy('Walk', claws, 1),
  Jog: walkBy('Jog', bow(claws, 0.05), 0.85),
  Sprint: walkBy('Sprint', bow(claws, 0.15), 0.9),
  ClawA: swipe('Right'),
  ClawB: swipe('Left'),
  Slam: [1.5, chain([[0, claws], [0.42, raised], [0.56, raised], [0.70, slammed], [0.95, slammed], [1.5, claws]])],
  Pounce: [1.5, chain([[0, claws], [0.32, crouched], [0.46, crouched], [0.62, inAir], [0.80, comingDown], [0.90, slammed], [1.10, slammed], [1.5, claws]])],
  Roar: [1.8, chain([[0, claws], [0.45, roar], [1.3, bow(roar, -0.06)], [1.8, claws]])],
  Hurt: [0.55, chain([[0, claws], [0.13, flinch], [0.55, claws]])],
  Broken: [1.1, chain([[0, claws], [0.15, flinch], [0.40, dazed], [0.75, bow(dazed, 0.06)], [1.1, claws]])],
  Death: [3, chain([[0, claws], [0.25, flinch], [0.85, down], [1.25, bow(down, 0.12, 0)], [1.65, onHands], [1.95, shift(onHands, 0, -0.05, 0.02)], [2.4, onChest], [3, onChest]])]
};
// is how fast the feet carry him in the game, for the three ways to walk
const paces = { Walk: 1.5, Jog: 4.3, Sprint: 6.8 };

const baked = Object.entries(moves).map(([name, [length, getPose, isLoop]]) => {
  const count = Math.round(length / FRAME) + 1;
  let times = Array.from({ length: count }, (_, i) => i * length / (count - 1));
  const worlds = times.map(time => getWorld(getPose(isLoop && time === length ? 0 : time)));
  if (paces[name]) {
    // gives each walk the pace that the game expects, so that no foot slides
    const speeds = soles.filter((_, i) => i % 2 === 1).flatMap(({ i, height }) => worlds.slice(1).map((world, k) => ({
      isDown: world[i].position.y < height + 0.04, speed: (worlds[k][i].position.z - world[i].position.z) / (times[k + 1] - times[k])
    }))).filter(item => item.isDown && item.speed > 0).map(item => item.speed).sort((a, b) => a - b);
    const own = speeds[Math.floor(speeds.length / 2)];
    times = times.map(time => time * own / paces[name]);
    console.log(name, own.toFixed(2), 'm/s, now lasts', times.at(-1).toFixed(2), 's');
  }
  return { name, times, worlds };
});

const result = new Document();
const buffer = result.createBuffer();
const store = (type, array) => result.createAccessor().setType(type).setArray(array).setBuffer(buffer);
const floats = (type, values) => store(type, new Float32Array(values));
const compose = ({ position: place, rotation }) => new Matrix4().compose(place, rotation, new Vector3(1, 1, 1));
const toLocals = world => world.map((bone, i) => {
  const local = parents[i] < 0 ? bone : split(compose(world[parents[i]]).invert().multiply(compose(bone)));
  return { translation: local.position.toArray(), rotation: local.rotation.toArray() };
});
const restLocals = toLocals(rest);
const scene = result.createScene();
const bones = names.map((name, i) => result.createNode(name).setTranslation(restLocals[i].translation).setRotation(restLocals[i].rotation));
bones.forEach((bone, i) => (parents[i] < 0 ? scene : bones[parents[i]]).addChild(bone));
const newSkin = result.createSkin().setInverseBindMatrices(floats('MAT4', rest.flatMap(bone => compose(bone).invert().toArray())));
bones.forEach(bone => newSkin.addJoint(bone));

for (const { name, times, worlds } of baked) {
  const locals = worlds.map(toLocals);
  const input = floats('SCALAR', times);
  const names = [name, ...{ Walk: ['WalkCalm'], Jog: ['Run'], Sprint: ['SprintCalm'] }[name] ?? []];
  for (const own of names) {
    const move = result.createAnimation(own);
    bones.forEach((bone, i) => {
      for (const [channel, type] of [['translation', 'VEC3'], ['rotation', 'VEC4']]) {
        const values = locals.map(frame => frame[i][channel]);
        if (values.some(value => value.some((number, k) => Math.abs(number - restLocals[i][channel][k]) > 1e-5))) {
          const sampler = result.createAnimationSampler().setInput(input).setOutput(floats(type, values.flat()));
          move.addSampler(sampler).addChannel(result.createAnimationChannel().setTargetNode(bone).setTargetPath(channel).setSampler(sampler));
        }
      }
    });
  }
}

const image = await sharp(primitive.getMaterial().getBaseColorTexture().getImage()).removeAlpha().jpeg({ quality: 90, chromaSubsampling: '4:4:4', mozjpeg: true }).toBuffer();
const material = result.createMaterial('Body').setMetallicFactor(0).setRoughnessFactor(0.88)
  .setBaseColorTexture(result.createTexture().setMimeType('image/jpeg').setImage(image));
const places = Array.from({ length: position.getCount() }, (_, i) => new Vector3(...position.getElement(i, [])).applyMatrix4(toGame).toArray()).flat();
const part = result.createPrimitive().setMaterial(material).setAttribute('POSITION', floats('VEC3', places));
for (const [semantic, type] of [['NORMAL', 'VEC3'], ['TEXCOORD_0', 'VEC2']]) {
  part.setAttribute(semantic, floats(type, primitive.getAttribute(semantic).getArray()));
}
const [joint, weight] = ['JOINTS_0', 'WEIGHTS_0'].map(name => Array.from(primitive.getAttribute(name).getArray()));
for (let i = 0; i < position.getCount(); i++) {
  const [x, y, z] = position.getElement(i, []);
  // knows the tail by its place between and behind the legs, in the space of the file
  const share = Math.abs(x) < 0.15 && y < 0.17 && y > -0.40 ? ease((-0.10 - z) / 0.08) : 0;
  if (share <= 0) {
    continue;
  }
  const own = [[indexOf('Tail'), share], ...[0, 1, 2].map(k => [joint[i * 4 + k], weight[i * 4 + k] * (1 - share)])];
  const sum = own.reduce((total, [, value]) => total + value, 0);
  own.forEach(([bone, value], k) => { [joint[i * 4 + k], weight[i * 4 + k]] = [bone, value / sum]; });
}
part.setAttribute('WEIGHTS_0', floats('VEC4', weight)).setAttribute('JOINTS_0', store('VEC4', new Uint8Array(joint))).setIndices(store('SCALAR', new Uint16Array(primitive.getIndices().getArray())));
scene.addChild(result.createNode('Body').setMesh(result.createMesh('Body').addPrimitive(part)).setSkin(newSkin));

const target = path.join(assets, 'Werewolf/werewolf.glb');
fs.mkdirSync(path.dirname(target), { recursive: true });
await io.write(target, result);
console.log(`${(fs.statSync(target).size / 1e6).toFixed(1)} MB`);
