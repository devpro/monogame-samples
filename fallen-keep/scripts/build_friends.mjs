// Makes a light copy of a person who only stands, and gives him a few bones so that he breathes and looks around.
// The result is in git, so this script only runs again to change a person:
//   npm install --prefix <packages> @gltf-transform/core@4 @gltf-transform/extensions@4 @gltf-transform/functions@4 meshoptimizer three@0.180.0 sharp
//   node fallen-keep/scripts/build_friends.mjs <packages> <original .glb> <wanderer, smith or vow>

import fs from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, source, kind] = process.argv.slice(2);
const require = createRequire(path.join(path.resolve(packages), 'package.json'));
const load = id => import(pathToFileURL(require.resolve(id)));
const { Document, NodeIO } = await load('@gltf-transform/core');
const { ALL_EXTENSIONS } = await load('@gltf-transform/extensions');
const { metalRough, simplifyPrimitive, weldPrimitive } = await load('@gltf-transform/functions');
const { MeshoptSimplifier } = await load('meshoptimizer');
const { Matrix4, Quaternion, Vector3 } = await import(pathToFileURL(path.join(path.resolve(packages), 'node_modules/three/build/three.module.js')));
const sharp = require('sharp');
await MeshoptSimplifier.ready;

// gives the height in meters, the triangles to keep, the height of the neck against the body, and how far the head turns
const people = {
  wanderer: { file: 'Wanderer/wanderer.glb', hasSeams: true, height: 1.8, triangles: 160000, neck: 0.845, turn: 0.10, size: 2048 },
  smith: { file: 'Smith/smith.glb', height: 1.92, triangles: 60000, neck: 0.85, turn: 0.10, size: 2048, arms: 0.2 },
  vow: { file: 'Vow/vow_knight.glb', height: 1.95, triangles: 90000, neck: 0.84, turn: 0.05, size: 2048, relief: 1024 }
};
const person = people[kind];

const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const document = await io.read(source);
await document.transform(metalRough());
const original = document.getRoot();
const smooth = (from, to, value) => { const share = Math.min(1, Math.max(0, (value - from) / (to - from))); return share * share * (3 - 2 * share); };

/** Reads each part where it stands, with its own skeleton at rest. */
const parts = original.listNodes().filter(node => node.getMesh()).flatMap(node => {
  const skin = node.getSkin();
  const bones = skin?.listJoints().map((joint, i) => new Matrix4().fromArray(joint.getWorldMatrix()).multiply(new Matrix4().fromArray(skin.getInverseBindMatrices().getElement(i, []))));
  const world = new Matrix4().fromArray(node.getWorldMatrix());
  return node.getMesh().listPrimitives().map(primitive => {
    const [position, normal, uv, joint, weight] = ['POSITION', 'NORMAL', 'TEXCOORD_0', 'JOINTS_0', 'WEIGHTS_0'].map(name => primitive.getAttribute(name));
    const places = [];
    const normals = [];
    for (let i = 0; i < position.getCount(); i++) {
      const [place, way] = [new Vector3(...position.getElement(i, [])), new Vector3(...normal.getElement(i, []))];
      if (bones) {
        const [index, share] = [joint.getElement(i, []), weight.getElement(i, [])];
        const [newPlace, newWay] = [new Vector3(), new Vector3()];
        index.forEach((bone, k) => {
          newPlace.addScaledVector(place.clone().applyMatrix4(bones[bone]), share[k]);
          newWay.addScaledVector(way.clone().transformDirection(bones[bone]), share[k]);
        });
        places.push(newPlace);
        normals.push(newWay.normalize());
      } else {
        places.push(place.applyMatrix4(world));
        normals.push(way.transformDirection(world));
      }
    }
    return { material: primitive.getMaterial(), places, normals, uvs: places.map((_, i) => uv.getElement(i, [])), indices: primitive.getIndices().getArray() };
  });
});

/** Leaves out the leaves that float in the air, because nothing here moves them. */
function dropFloating(part, solid) {
  const links = Uint32Array.from(part.places, (_, i) => i);
  const find = i => { while (links[i] !== i) { i = links[i] = links[links[i]]; } return i; };
  const same = new Map();
  part.places.forEach((place, i) => {
    const key = place.toArray().map(value => Math.round(value * 5000)).join();
    if (same.has(key)) {
      links[find(i)] = find(same.get(key));
    }
    same.set(key, i);
  });
  for (let i = 0; i < part.indices.length; i += 3) {
    links[find(part.indices[i])] = find(part.indices[i + 1]);
    links[find(part.indices[i])] = find(part.indices[i + 2]);
  }
  const groups = new Map();
  part.places.forEach((place, i) => { const key = find(i); groups.set(key, (groups.get(key) ?? { near: false })); groups.get(key).near ||= isNear(place); });
  part.indices = part.indices.filter((_, i) => groups.get(find(part.indices[i - i % 3])).near);
  function isNear(place) {
    const cell = place.toArray().map(value => Math.floor(value / 0.03));
    return [-1, 0, 1].some(x => [-1, 0, 1].some(y => [-1, 0, 1].some(z => solid.has([cell[0] + x, cell[1] + y, cell[2] + z].join()))));
  }
}
if (kind === 'vow') {
  const solid = new Set(parts.filter(part => !part.material.getName().startsWith('roses')).flatMap(part => part.places.map(place => place.toArray().map(value => Math.floor(value / 0.03)).join())));
  parts.filter(part => part.material.getName().startsWith('roses')).forEach(part => dropFloating(part, solid));
}

const used = parts.flatMap(part => [...new Set(part.indices)].map(i => part.places[i]));
const low = used.reduce((sum, place) => sum.min(place), new Vector3(Infinity, Infinity, Infinity));
const high = used.reduce((sum, place) => sum.max(place), new Vector3(-Infinity, -Infinity, -Infinity));
const scale = person.height / (high.y - low.y);
// stands on the middle of his feet
const feet = used.filter(place => place.y < low.y + (high.y - low.y) * 0.06);
const middle = feet.reduce((sum, place) => sum.add(place), new Vector3()).divideScalar(feet.length);
parts.forEach(part => part.places.forEach(place => place.sub(new Vector3(middle.x, low.y, middle.z)).multiplyScalar(scale)));

const result = new Document();
const buffer = result.createBuffer();
const store = (type, array) => result.createAccessor().setType(type).setArray(array).setBuffer(buffer);
const floats = (type, values) => store(type, new Float32Array(values));
const scene = result.createScene();
const neck = person.neck * person.height;
const chest = 0.58 * person.height;
const shoulder = 0.80 * person.height;
const joints = [['Root', -1, [0, 0, 0]], ['Chest', 0, [0, chest, 0]], ['Head', 1, [0, neck, 0]], ['LeftArm', 1, [0.2, shoulder, 0]], ['RightArm', 1, [-0.2, shoulder, 0]]];
const local = joints.map(([, parent, place]) => parent < 0 ? place : place.map((value, k) => value - joints[parent][2][k]));
const bones = joints.map(([name], i) => result.createNode(name).setTranslation(local[i]));
bones.forEach((bone, i) => (joints[i][1] < 0 ? scene : bones[joints[i][1]]).addChild(bone));
const skin = result.createSkin().setInverseBindMatrices(floats('MAT4', joints.flatMap(([, , place]) => new Matrix4().makeTranslation(-place[0], -place[1], -place[2]).toArray())));
bones.forEach(bone => skin.addJoint(bone));

function getWeights({ x, y, z }) {
  const up = smooth(chest - 0.10, chest + 0.14, y);
  const isHead = smooth(neck - 0.05, neck + 0.05, y) * (1 - smooth(0.17, 0.24, Math.hypot(x, z)));
  // follows the line from the shoulder to the hand, which hangs away from the body
  const along = Math.min(1, Math.max(0, ((Math.abs(x) - 0.2) * 0.34 + (shoulder - y) * 0.62) / (0.34 ** 2 + 0.62 ** 2)));
  const apart = Math.hypot(Math.abs(x) - 0.2 - along * 0.34, y - shoulder + along * 0.62);
  const arm = person.arms ? smooth(0.17, 0.27, Math.abs(x)) * (1 - smooth(0.13, 0.18, apart)) * (1 - isHead) * smooth(0.02, 0.2, along + 0.1) : 0;
  const own = Math.max(up, arm);
  const list = [1 - own, (own - arm) * (1 - isHead), own * isHead, arm];
  return { joints: [0, 1, 2, x > 0 ? 3 : 4], weights: list };
}

const textures = new Map();
async function copyTexture(texture, size, isColor, isSurface) {
  if (!texture) {
    return null;
  }
  if (!textures.has(texture)) {
    let image = sharp(texture.getImage()).resize(size, size, { fit: 'inside', withoutEnlargement: true });
    const hasHoles = isColor && (await sharp(texture.getImage()).stats()).isOpaque === false;
    if (isSurface) {
      // fills the red, which the game reads as the light that reaches a corner
      image = image.removeAlpha().linear([0, 1, 1], [255, 0, 0]);
    }
    const bytes = hasHoles ? await image.png({ compressionLevel: 9 }).toBuffer() : await image.removeAlpha().jpeg({ quality: 88, chromaSubsampling: '4:4:4', mozjpeg: true }).toBuffer();
    textures.set(texture, result.createTexture().setMimeType(hasHoles ? 'image/png' : 'image/jpeg').setImage(bytes));
  }
  return textures.get(texture);
}

const total = parts.reduce((sum, part) => sum + part.indices.length / 3, 0);
const share = Math.min(1, person.triangles / total);
const materials = new Map();
let triangles = 0;
for (const [i, part] of parts.entries()) {
  if (part.indices.length === 0) {
    continue;
  }
  const old = part.material;
  if (!materials.has(old)) {
    const metal = await copyTexture(old.getMetallicRoughnessTexture(), person.size / 2, false, true);
    materials.set(old, result.createMaterial(old.getName()).setMetallicFactor(old.getMetallicFactor()).setRoughnessFactor(old.getRoughnessFactor()).setBaseColorFactor(old.getBaseColorFactor())
      .setBaseColorTexture(await copyTexture(old.getBaseColorTexture(), person.size, true, false)).setNormalTexture(await copyTexture(old.getNormalTexture(), person.relief ?? person.size, false, false)).setMetallicRoughnessTexture(metal));
  }
  const weights = part.places.map(getWeights);
  const primitive = result.createPrimitive().setMaterial(materials.get(old))
    .setAttribute('POSITION', floats('VEC3', part.places.flatMap(place => place.toArray())))
    .setAttribute('NORMAL', floats('VEC3', part.normals.flatMap(way => way.toArray())))
    .setAttribute('TEXCOORD_0', floats('VEC2', part.uvs.flat()))
    .setAttribute('JOINTS_0', store('VEC4', new Uint8Array(weights.flatMap(item => item.joints))))
    .setAttribute('WEIGHTS_0', floats('VEC4', weights.flatMap(item => item.weights)))
    .setIndices(store('SCALAR', new Uint32Array(part.indices)));
  weldPrimitive(primitive);
  if (share < 1) {
    simplifyPrimitive(primitive, { simplifier: MeshoptSimplifier, ratio: share, error: 0.004, lockBorder: Boolean(person.hasSeams) });
  }
  const indices = primitive.getIndices();
  if (primitive.getAttribute('POSITION').getCount() > 65535) {
    throw new Error(`Part ${i} has ${primitive.getAttribute('POSITION').getCount()} corners, which is too much for one part`);
  }
  indices.setArray(new Uint16Array(indices.getArray()));
  triangles += indices.getCount() / 3;
  scene.addChild(result.createNode(`Body${i}`).setMesh(result.createMesh(`Body${i}`).addPrimitive(primitive)).setSkin(skin));
}

// breathes three times while the head looks around once
const LENGTH = 12;
const times = Array.from({ length: 97 }, (_, i) => i * LENGTH / 96);
const input = floats('SCALAR', times);
const idle = result.createAnimation('Idle');
const wave = (time, count, shift = 0) => Math.sin((time * count / LENGTH + shift) * Math.PI * 2);
const turn = (x, y, z) => new Quaternion().setFromAxisAngle(new Vector3(1, 0, 0), x).premultiply(new Quaternion().setFromAxisAngle(new Vector3(0, 1, 0), y)).premultiply(new Quaternion().setFromAxisAngle(new Vector3(0, 0, 1), z)).toArray();
const arms = person.arms ?? 0;
const addTrack = (bone, target, type, getValue) => {
  const sampler = result.createAnimationSampler().setInput(input).setOutput(floats(type, times.flatMap(getValue)));
  idle.addSampler(sampler).addChannel(result.createAnimationChannel().setTargetNode(bones[bone]).setTargetPath(target).setSampler(sampler));
};
addTrack(1, 'translation', 'VEC3', time => [0, local[1][1] + wave(time, 3) * 0.003, 0]);
addTrack(1, 'rotation', 'VEC4', time => turn(wave(time, 3) * 0.010, 0, wave(time, 1) * 0.006));
addTrack(2, 'rotation', 'VEC4', time => turn(wave(time, 3, 0.5) * 0.008 + 0.02 * wave(time, 1, 0.3), person.turn * (wave(time, 1) + 0.4 * wave(time, 2, 0.2)), 0));
if (arms > 0) {
  addTrack(3, 'rotation', 'VEC4', time => turn(wave(time, 3, 0.3) * 0.012, 0, -arms + wave(time, 3) * 0.008));
  addTrack(4, 'rotation', 'VEC4', time => turn(wave(time, 3, 0.4) * 0.012, 0, arms - wave(time, 3) * 0.008));
}

const target = path.join(import.meta.dirname, '../src/FallenKeep/Assets', person.file);
fs.mkdirSync(path.dirname(target), { recursive: true });
await io.write(target, result);
console.log(`${person.file}: ${(fs.statSync(target).size / 1e6).toFixed(1)} MB, ${triangles} triangles of ${total}, size ${high.clone().sub(low).multiplyScalar(scale).toArray().map(value => value.toFixed(2))}`);
