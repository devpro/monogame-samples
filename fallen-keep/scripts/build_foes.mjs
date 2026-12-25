// Gives the moves of knight.glb to another knight, whose bones have other names and whose arms rest in another pose.
// The result is in git, so this script only runs again to change a move or to add a foe:
//   npm install --prefix <packages> @gltf-transform/core@4 three@0.180.0 sharp
//   node fallen-keep/scripts/build_foes.mjs <packages> <original .glb> <stelae, black, hollow or viking>

import fs from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, source, kind, hammerFolder, daggerFolder] = process.argv.slice(2);
const folder = path.resolve(packages);
const require = createRequire(path.join(folder, 'package.json'));
const { Document, NodeIO } = await import(pathToFileURL(require.resolve('@gltf-transform/core')));
const { Matrix4, Quaternion, Vector3 } = await import(pathToFileURL(path.join(folder, 'node_modules/three/build/three.module.js')));
const sharp = require('sharp');
const assets = path.join(import.meta.dirname, '../src/FallenKeep/Assets');

// lists the bones of each foe: the one of the knight, the one of the foe, and the bone that shows where it points
const foes = {
  stelae: {
    file: 'Stelae/stelae_knight.glb',
    bones: [
      ['CenterRoot', 'Hips'], ['CenterSpineA', 'Spine'], ['CenterSpineB', 'Spine2'], ['CenterNeck', 'Neck'], ['CenterHead', 'Head'],
      ...['Left', 'Right'].flatMap(side => [
        [`${side}Collar`, `${side}Shoulder`], [`${side}Shoulder`, `${side}Arm`, `${side}Elbow`], [`${side}Elbow`, `${side}ForeArm`, `${side}Hand`],
        [`${side}Hand`, `${side}Hand`], [`${side}Hip`, `${side}UpLeg`, `${side}Knee`], [`${side}Knee`, `${side}Leg`, `${side}Foot`],
        [`${side}Foot`, `${side}Foot`], [`${side}MiddleToe`, `${side}ToeBase`]
      ])
    ],
    isSword: mesh => mesh.getName().startsWith('sword'),
    holder: 'LeftHand',
    size: 2048
  },
  black: {
    file: 'BlackKnight/black_knight.glb',
    bones: [
      ['CenterRoot', 'Root_M'], ['CenterSpineA', 'Spine1_M'], ['CenterSpineB', 'Chest_M'], ['CenterNeck', 'Neck_M'], ['CenterHead', 'Head_M'],
      ...[['Left', 'L'], ['Right', 'R']].flatMap(([side, letter]) => [
        [`${side}Collar`, `Scapula_${letter}`], [`${side}Shoulder`, `Shoulder_${letter}`, `${side}Elbow`], [`${side}Elbow`, `Elbow_${letter}`, `${side}Hand`],
        [`${side}Hand`, `Wrist_${letter}`, `${side}MiddleFingerA`], [`${side}Hip`, `Hip_${letter}`, `${side}Knee`], [`${side}Knee`, `Knee_${letter}`, `${side}Foot`],
        [`${side}Foot`, `Ankle_${letter}`], [`${side}MiddleToe`, `Toes_${letter}`],
        ...['Middle', 'Thumb'].flatMap(finger => ['A', 'B', 'C'].map((joint, i) => [
          `${side}${finger === 'Thumb' ? 'Thumb' : 'MiddleFinger'}${joint}`, `${finger}Finger${i + 1}_${letter}`,
          i < 2 ? `${side}${finger === 'Thumb' ? 'Thumb' : 'MiddleFinger'}${'BC'[i]}` : undefined
        ]))
      ])
    ],
    isSword: mesh => mesh.getName().startsWith('Flamberge'),
    holder: 'weapon_R',
    front: ['Skirt_M', 'Belt_M'],
    back: ['BackSkirt_M'],
    size: 1024
  },
  // comes from rig_hollow.mjs, and takes the war hammer of Poly Haven too, which his master carries
  hollow: {
    file: 'Hollow/hollow_warrior.glb',
    bones: [
      ['CenterRoot', 'Hips'], ['CenterSpineA', 'Spine'], ['CenterSpineB', 'Chest'], ['CenterNeck', 'Neck'], ['CenterHead', 'Head'],
      ...['Left', 'Right'].flatMap(side => [
        [`${side}Collar`, `${side}Collar`], [`${side}Shoulder`, `${side}Arm`, `${side}Elbow`], [`${side}Elbow`, `${side}ForeArm`, `${side}Hand`],
        [`${side}Hand`, `${side}Hand`], [`${side}Hip`, `${side}UpLeg`, `${side}Knee`], [`${side}Knee`, `${side}Leg`, `${side}Foot`],
        [`${side}Foot`, `${side}Foot`], [`${side}MiddleToe`, `${side}Toe`]
      ])
    ],
    isSword: mesh => mesh.getName() === 'Sword',
    holder: 'RightHand',
    size: 2048
  },
  // comes from split_viking.mjs, and holds his spear and his shield all the time
  viking: {
    file: 'Viking/viking.glb',
    bones: [
      ['CenterRoot', 'pelvis'], ['CenterSpineA', 'spine_01'], ['CenterSpineB', 'spine_03'], ['CenterNeck', 'neck_01'], ['CenterHead', 'head'],
      ...[['Left', 'l'], ['Right', 'r']].flatMap(([side, letter]) => [
        [`${side}Collar`, `clavicle_${letter}`], [`${side}Shoulder`, `upperarm_${letter}`, `${side}Elbow`], [`${side}Elbow`, `lowerarm_${letter}`, `${side}Hand`],
        [`${side}Hand`, `hand_${letter}`, `${side}MiddleFingerA`], [`${side}Hip`, `thigh_${letter}`, `${side}Knee`], [`${side}Knee`, `calf_${letter}`, `${side}Foot`],
        [`${side}Foot`, `foot_${letter}`], [`${side}MiddleToe`, `ball_${letter}`],
        ...['Index', 'Ring', 'Pinky', 'Middle', 'Thumb'].flatMap(finger => ['A', 'B', 'C'].map((joint, i) => [
          `${side}${finger}${finger === 'Thumb' ? '' : 'Finger'}${joint}`, `${finger.toLowerCase()}_0${i + 1}_${letter}`,
          i < 2 ? `${side}${finger}${finger === 'Thumb' ? '' : 'Finger'}${'BC'[i]}` : undefined
        ]))
      ])
    ],
    isSword: mesh => mesh.getName() === 'Sword',
    // is the bone from which the point of the spear is the farthest end
    holder: 'foot_l',
    grip: 0.42,
    isAlwaysArmed: true,
    size: 1024
  }
};
const foe = foes[kind];

// leaves out the moves that only the player makes
const playerMoves = ['Stab', 'Roll', 'RollCalm', 'KneelDown', 'Kneel', 'Drink', 'Block', 'Crouch', 'CrouchWalk'];

const simplify = name => name.replace(/^QuickRigCharacter_/, '').replace(/_0\d+$/, '');
const toMatrix = values => new Matrix4().fromArray(values);

function split(matrix) {
  const [position, rotation, scale] = [new Vector3(), new Quaternion(), new Vector3()];
  matrix.decompose(position, rotation, scale);
  return { position, rotation };
}

const join = (position, rotation) => new Matrix4().compose(position, rotation, new Vector3(1, 1, 1));

/** Reads the pose in which each bone was tied to the skin. */
function readBinds(skin) {
  const inverse = skin.getInverseBindMatrices().getArray();
  return new Map(skin.listJoints().map((joint, i) => [joint, toMatrix(inverse.slice(i * 16, i * 16 + 16)).invert()]));
}

const io = new NodeIO();
const knight = (await io.read(path.join(assets, 'Knight/knight.glb'))).getRoot();
const [knightSkin] = knight.listSkins();
const knightRest = new Map([...readBinds(knightSkin)].map(([joint, matrix]) => [joint.getName(), split(matrix)]));

/** Plays a move of the knight, and gives the places of his bones for each frame. */
function play(animation) {
  const channels = animation.listChannels();
  const times = channels[0].getSampler().getInput().getArray();
  const values = new Map(channels.map(channel => [`${channel.getTargetNode().getName()} ${channel.getTargetPath()}`, channel.getSampler().getOutput()]));
  const frames = Array.from(times, (_, frame) => {
    const world = new Map();
    const place = node => {
      const name = node.getName();
      if (!world.has(name)) {
        const local = join(
          new Vector3(...(values.get(`${name} translation`)?.getElement(frame, []) ?? node.getTranslation())),
          new Quaternion(...(values.get(`${name} rotation`)?.getElement(frame, []) ?? node.getRotation())));
        const parent = node.getParentNode();
        world.set(name, parent ? place(parent).clone().multiply(local) : local);
      }
      return world.get(name);
    };
    knightSkin.listJoints().forEach(place);
    return world;
  });
  return { times, frames };
}

const original = (await io.read(source)).getRoot();
const nodes = original.listNodes().filter(node => node.getMesh());
const swordNode = nodes.find(node => foe.isSword(node.getMesh()));
const shieldNode = nodes.find(node => node.getMesh().getName() === 'Shield');
const bodyNodes = nodes.filter(node => node !== swordNode && node !== shieldNode);
const joints = bodyNodes[0].getSkin().listJoints();
const names = joints.map(joint => simplify(joint.getName()));
const parents = joints.map(joint => joints.indexOf(joint.getParentNode()));
const binds = [...readBinds(bodyNodes[0].getSkin()).values()];

// makes the foe as tall as the knight, with his soles on the ground
const heights = bodyNodes.flatMap(node => node.getMesh().listPrimitives()).map(primitive => primitive.getAttribute('POSITION').getMin([])[1]);
const ground = Math.min(...heights);
const own = name => binds[names.indexOf(name)];
const boneOf = new Map(foe.bones.map(([from, to, next]) => [to, { from, next }]));
const ownName = new Map(foe.bones.map(([from, to]) => [from, to]));
const scale = knightRest.get('CenterHead').position.y / (split(own(ownName.get('CenterHead'))).position.y - ground);
const toKnightSize = new Matrix4().makeScale(scale, scale, scale).multiply(new Matrix4().makeTranslation(0, -ground, 0));
const rest = binds.map(bind => {
  const { position, rotation } = split(bind);
  return { position: position.applyMatrix4(toKnightSize), rotation };
});
const restOf = from => rest[names.indexOf(ownName.get(from))];

/** Starts from the same direction, because the arms and legs of the two bodies are not spread as wide. */
function align(from) {
  const { next } = boneOf.get(ownName.get(from));
  if (!next) {
    return from.endsWith('Hand') ? align(from.replace('Hand', 'Elbow')) : new Quaternion();
  }
  const way = pose => pose(next).position.clone().sub(pose(from).position).normalize();
  return new Quaternion().setFromUnitVectors(way(restOf), way(name => knightRest.get(name)));
}

/** Finds the handle, the blade and the edge of the sword, in the space of its own file. */
function measureSword() {
  const [primitive] = swordNode.getMesh().listPrimitives();
  const skin = swordNode.getSkin();
  const world = skin
    ? toMatrix(skin.listJoints()[1].getWorldMatrix()).multiply(readBinds(skin).get(skin.listJoints()[1]).clone().invert())
    : toMatrix(swordNode.getWorldMatrix());
  const places = Array.from({ length: primitive.getAttribute('POSITION').getCount() }, (_, i) => new Vector3(...primitive.getAttribute('POSITION').getElement(i, [])));
  const holder = joints[names.indexOf(foe.holder)].getWorldTranslation();
  const hand = new Vector3(...holder).applyMatrix4(world.clone().invert());
  const farthest = from => places.reduce((best, place) => place.distanceToSquared(from) > best.distanceToSquared(from) ? place : best);
  const tip = farthest(hand);
  const blade = tip.clone().sub(farthest(tip)).normalize();
  const middle = places.reduce((sum, place) => sum.add(place), new Vector3()).divideScalar(places.length);
  const butt = farthest(tip);
  const grip = middle.addScaledVector(blade, (foe.grip ? butt.clone().lerp(tip, foe.grip) : hand).clone().sub(middle).dot(blade));
  // turns around the blade, and keeps the direction in which the sword is the widest
  const side = new Vector3(1, 0, 0).cross(blade).lengthSq() > 0.1 ? new Vector3(1, 0, 0).cross(blade).normalize() : new Vector3(0, 0, 1).cross(blade).normalize();
  const other = blade.clone().cross(side);
  const wide = way => Math.max(...places.map(place => Math.abs(place.clone().sub(grip).dot(way))));
  const edge = Array.from({ length: 36 }, (_, i) => side.clone().multiplyScalar(Math.cos(i * Math.PI / 36)).addScaledVector(other, Math.sin(i * Math.PI / 36)))
    .reduce((best, way) => wide(way) > wide(best) ? way : best);
  return { primitive, grip, blade, edge, size: new Vector3().setFromMatrixScale(world).x };
}

const sword = measureSword();
const bodySize = new Vector3().setFromMatrixScale(toMatrix(joints[names.indexOf(ownName.get('CenterHead'))].getWorldMatrix())).x;
const swordSize = sword.size / bodySize * scale;
const knightSword = knight.listMeshes().find(mesh => mesh.getName() === 'Sword').listPrimitives()[0].getAttribute('POSITION');
const [low, high] = [knightSword.getMin([])[1], knightSword.getMax([])[1]];
const restWeapon = knightRest.get('weapon');
const animations = new Map(knight.listAnimations().map(animation => [animation.getName(), animation]));
const ready = play(animations.get('Ready')).frames[0];
const idle = play(animations.get('Idle')).frames[0];

/** Ties the sword to a bone, so that it points as the sword of the knight does. */
function tie(pose, bone, getPlace, tool = sword, toolSize = swordSize) {
  const turn = split(pose.get(bone)).rotation.invert().multiply(split(pose.get('weapon')).rotation).multiply(restWeapon.rotation.clone().invert());
  const back = align(bone).multiply(restOf(bone).rotation).invert().multiply(knightRest.get(bone).rotation).multiply(turn);
  // knows that the sword of the knight points down in its file, with its edges to the left and to the right
  const [blade, edge] = [new Vector3(0, -1, 0).applyQuaternion(back), new Vector3(1, 0, 0).applyQuaternion(back)];
  const to = new Matrix4().makeBasis(edge, blade, edge.clone().cross(blade));
  const from = new Matrix4().makeBasis(tool.edge, tool.blade, tool.edge.clone().cross(tool.blade));
  const place = getPlace(blade);
  return new Matrix4().makeTranslation(place.x, place.y, place.z).multiply(to).multiply(from.invert())
    .multiply(new Matrix4().makeScale(toolSize, toolSize, toolSize)).multiply(new Matrix4().makeTranslation(-tool.grip.x, -tool.grip.y, -tool.grip.z));
}

const intoBone = (from, place) => place.clone().sub(restOf(from).position).applyQuaternion(restOf(from).rotation.clone().invert());
const palm = ownName.has('RightMiddleFingerA')
  ? ['RightMiddleFingerA', 'RightMiddleFingerB', 'RightThumbC'].reduce((sum, name) => sum.add(restOf(name).position), new Vector3()).divideScalar(3)
  : restOf('RightHand').position.clone().add(restOf('RightHand').position.clone().sub(restOf('RightElbow').position).normalize().multiplyScalar(0.10));
const inHand = tie(ready, 'RightHand', () => intoBone('RightHand', palm));
const onBack = tie(idle, 'CenterSpineB', () => {
  // keeps the handle over the same shoulder, but a little farther from a back that wears more
  const grip = new Vector3(restWeapon.position.x, low + (high - low) * 0.66, restWeapon.position.z).sub(restWeapon.position).applyQuaternion(restWeapon.rotation.clone().invert());
  const place = grip.applyMatrix4(idle.get('CenterSpineB').clone().invert().multiply(idle.get('weapon')));
  const world = place.applyQuaternion(knightRest.get('CenterSpineB').rotation).add(new Vector3(0, 0, -0.10));
  return world.applyQuaternion(restOf('CenterSpineB').rotation.clone().invert());
});

/** Gives the world pose of the foe that shows a pose of the knight. */
function transfer(pose, isInHand) {
  const turns = new Map([...ownName.keys()].map(from => [from, split(pose.get(from)).rotation.multiply(knightRest.get(from).rotation.clone().invert())]));
  const hips = pose.get('CenterRoot');
  const ratio = restOf('CenterRoot').position.y / knightRest.get('CenterRoot').position.y;
  const place = restOf('CenterRoot').position.clone().add(split(hips).position.sub(knightRest.get('CenterRoot').position).multiplyScalar(ratio));
  const world = [];
  const getWorld = i => world[i] ??= (() => {
    const parent = parents[i];
    const local = parent < 0 ? join(rest[i].position, rest[i].rotation) : join(rest[parent].position, rest[parent].rotation).invert().multiply(join(rest[i].position, rest[i].rotation));
    const { position, rotation } = split(parent < 0 ? local : getWorld(parent).clone().multiply(local));
    const from = boneOf.get(names[i])?.from;
    if (from) {
      return join(from === 'CenterRoot' ? place : position, turns.get(from).clone().multiply(align(from)).multiply(rest[i].rotation));
    }
    const isFront = foe.front?.includes(names[i]);
    if (!isFront && !foe.back?.includes(names[i])) {
      return join(position, rotation);
    }
    // lifts the cloth with the leg that is the farthest on its side, so that no knee comes through
    const angles = ['LeftHip', 'RightHip'].map(hip => {
      const leg = new Vector3(0, -1, 0).applyQuaternion(turns.get(hip)).applyQuaternion(turns.get('CenterRoot').clone().invert());
      return Math.atan2(leg.z, -leg.y);
    });
    const angle = isFront ? Math.min(1.5, Math.max(0, ...angles)) : Math.max(-1.2, Math.min(0, ...angles));
    const lift = new Quaternion().setFromAxisAngle(new Vector3(1, 0, 0), -angle * 0.9);
    return join(position, turns.get('CenterRoot').clone().multiply(lift).multiply(rest[i].rotation));
  })();
  names.forEach((_, i) => getWorld(i));
  // gives the sword a bone without a scale, because its corners are already stored at their size
  const bone = isInHand ? 'RightHand' : 'CenterSpineB';
  world.push(world[names.indexOf(ownName.get(bone))].clone().multiply(isInHand ? new Matrix4() : onBack.clone().multiply(inHand.clone().invert())));
  return world;
}

const result = new Document();
const buffer = result.createBuffer();
const store = (type, array) => result.createAccessor().setType(type).setArray(array).setBuffer(buffer);
const floats = (type, values) => store(type, new Float32Array(values));
const allNames = [...names, 'weapon'];
const allParents = [...parents, -1];
const restWorld = [...rest.map(({ position, rotation }) => join(position, rotation)), join(restOf('RightHand').position, restOf('RightHand').rotation)];
const toLocals = world => world.map((matrix, i) => {
  const { position, rotation } = split(allParents[i] < 0 ? matrix : world[allParents[i]].clone().invert().multiply(matrix));
  return { translation: position.toArray(), rotation: rotation.toArray() };
});
const restLocals = toLocals(restWorld);
const bones = allNames.map((name, i) => result.createNode(name).setTranslation(restLocals[i].translation).setRotation(restLocals[i].rotation));
const scene = result.createScene();
bones.forEach((bone, i) => (allParents[i] < 0 ? scene : bones[allParents[i]]).addChild(bone));
const skin = result.createSkin().setInverseBindMatrices(floats('MAT4', restWorld.flatMap(matrix => matrix.clone().invert().toArray())));
bones.forEach(bone => skin.addJoint(bone));

const textures = new Map();
async function copyTexture(texture, isColor, isSurface) {
  if (!texture) {
    return null;
  }
  if (!textures.has(texture)) {
    const size = isColor ? 2048 : foe.size;
    let image = sharp(texture.getImage()).resize(size, size, { fit: 'inside', withoutEnlargement: true });
    // keeps the holes of a torn cloth, which a JPEG cannot store
    const hasHoles = isColor && (await sharp(texture.getImage()).stats()).isOpaque === false;
    if (isSurface) {
      // fills the red, which the game reads as the light that reaches a corner
      image = image.removeAlpha().linear([0, 1, 1], [255, 0, 0]);
    }
    const bytes = hasHoles
      ? await image.png({ palette: true, quality: 95 }).toBuffer()
      : await image.removeAlpha().jpeg({ quality: 88, chromaSubsampling: '4:4:4', mozjpeg: true }).toBuffer();
    textures.set(texture, result.createTexture().setMimeType(hasHoles ? 'image/png' : 'image/jpeg').setImage(bytes));
  }
  return textures.get(texture);
}

/** Adds a part that bends with the skin, or that hangs on one bone. */
async function addPart(name, primitive, matrix, bone = -1) {
  const isRigid = bone >= 0;
  const old = primitive.getMaterial();
  const material = result.createMaterial(name).setMetallicFactor(old.getMetallicFactor()).setRoughnessFactor(old.getRoughnessFactor())
    .setBaseColorTexture(await copyTexture(old.getBaseColorTexture(), true, false)).setNormalTexture(await copyTexture(old.getNormalTexture(), false, false))
    .setMetallicRoughnessTexture(await copyTexture(old.getMetallicRoughnessTexture(), false, true));
  const position = primitive.getAttribute('POSITION');
  const read = (semantic, change) => Array.from({ length: position.getCount() }, (_, i) => change(new Vector3(...primitive.getAttribute(semantic).getElement(i, [])))).flatMap(value => value.toArray());
  const part = result.createPrimitive().setMaterial(material)
    .setAttribute('POSITION', floats('VEC3', read('POSITION', value => value.applyMatrix4(matrix))))
    .setAttribute('NORMAL', floats('VEC3', read('NORMAL', value => value.transformDirection(matrix))))
    .setAttribute('TEXCOORD_0', floats('VEC2', primitive.getAttribute('TEXCOORD_0').getArray()))
    .setAttribute('JOINTS_0', store('VEC4', new Uint8Array(isRigid ? Array.from({ length: position.getCount() }, () => [bone, 0, 0, 0]).flat() : primitive.getAttribute('JOINTS_0').getArray())))
    .setAttribute('WEIGHTS_0', floats('VEC4', isRigid ? Array.from({ length: position.getCount() }, () => [1, 0, 0, 0]).flat() : primitive.getAttribute('WEIGHTS_0').getArray()))
    .setIndices(store('SCALAR', new Uint16Array(primitive.getIndices().getArray())));
  scene.addChild(result.createNode(name).setMesh(result.createMesh(name).addPrimitive(part)).setSkin(skin));
}

for (const [i, node] of bodyNodes.entries()) {
  await addPart(`Body${i}`, node.getMesh().listPrimitives()[0], toKnightSize);
}
const weapon = allNames.length - 1;
await addPart('Sword', sword.primitive, restWorld.at(-1).clone().multiply(inHand), weapon);
if (shieldNode) {
  // ties the shield to the left arm, so that it covers the chest while he stands ready
  const [primitive] = shieldNode.getMesh().listPrimitives();
  const [low, high] = [primitive.getAttribute('POSITION').getMin([]), primitive.getAttribute('POSITION').getMax([])];
  const middle = new Vector3(...low).add(new Vector3(...high)).multiplyScalar(0.5);
  const elbow = names.indexOf(ownName.get('LeftElbow'));
  const pose = transfer(ready, true);
  const [arm, hand] = [elbow, names.indexOf(ownName.get('LeftHand'))].map(i => split(pose[i]).position);
  const way = new Vector3(0.35, 0.05, 1).normalize();
  const place = arm.clone().lerp(hand, 0.85).addScaledVector(way, 0.17);
  // looks to the back in its file, because he wears it there
  const turn = new Quaternion().setFromUnitVectors(new Vector3(0, 0, -1), way);
  const held = new Matrix4().makeTranslation(place.x, place.y, place.z).multiply(new Matrix4().makeRotationFromQuaternion(turn))
    .multiply(new Matrix4().makeScale(scale, scale, scale)).multiply(new Matrix4().makeTranslation(-middle.x, -middle.y, -middle.z));
  await addPart('Shield', primitive, restWorld[elbow].clone().multiply(pose[elbow].clone().invert()).multiply(held), elbow);
}
for (const [name, toolFolder, file, length] of [['Hammer', hammerFolder, 'ornate_war_hammer_1k.gltf', 1.25], ['Dagger', daggerFolder, 'ornate_medieval_dagger_1k.gltf', 0.62]]) {
  if (!toolFolder) {
    continue;
  }
  const hammer = (await io.read(path.join(toolFolder, file))).getRoot().listMeshes()[0].listPrimitives()[0];
  const [from, to] = [hammer.getAttribute('POSITION').getMin([]), hammer.getAttribute('POSITION').getMax([])];
  // stands upright in its file, with the beak along X
  const tool = { grip: new Vector3(0, from[1] + (to[1] - from[1]) * 0.2, 0), blade: new Vector3(0, 1, 0), edge: new Vector3(1, 0, 0) };
  await addPart(name, hammer, restWorld.at(-1).clone().multiply(tie(ready, 'RightHand', () => intoBone('RightHand', palm), tool, length / (to[1] - from[1]))), weapon);
}

const held = split(ready.get('RightHand').clone().invert().multiply(ready.get('weapon'))).position;
// shows the moves with a weapon where the others have it on the back
const armed = { Idle: 'Ready', WalkCalm: 'Walk', Run: 'Jog', SprintCalm: 'Sprint' };
for (const name of [...animations.keys()].filter(name => !playerMoves.includes(name))) {
  const { times, frames } = play(animations.get(foe.isAlwaysArmed ? armed[name] ?? name : name));
  const isInHand = foe.isAlwaysArmed || split(frames[0].get('RightHand').clone().invert().multiply(frames[0].get('weapon'))).position.distanceTo(held) < 0.01;
  const locals = frames.map(pose => toLocals(transfer(pose, isInHand)));
  const input = floats('SCALAR', times);
  const move = result.createAnimation(name);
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

const target = path.join(assets, foe.file);
fs.mkdirSync(path.dirname(target), { recursive: true });
await io.write(target, result);
console.log(`${foe.file}: ${(fs.statSync(target).size / 1e6).toFixed(1)} MB, scale ${scale.toFixed(4)}, sword ${swordSize.toFixed(4)}`);
