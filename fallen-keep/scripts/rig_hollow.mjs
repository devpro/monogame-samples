// Gives a skeleton to the Hollow Warrior, whose file is a statue of two million triangles. Then build_foes.mjs gives him the moves:
//   npm install --prefix <packages> @gltf-transform/core@4 @gltf-transform/extensions@4 @gltf-transform/functions@4 meshoptimizer three@0.180.0 sharp
//   node fallen-keep/scripts/rig_hollow.mjs <packages> <original .glb> <rigged .glb>
//   node fallen-keep/scripts/build_foes.mjs <packages> <rigged .glb> hollow <folder of the war hammer> <folder of the dagger>

import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, source, target] = process.argv.slice(2);
const require = createRequire(path.join(path.resolve(packages), 'package.json'));
const load = async id => {
  const module = await import(pathToFileURL(require.resolve(id)));
  return module.default?.Document || module.default?.weld || module.default?.MeshoptSimplifier ? module.default : module;
};
const { Document, NodeIO } = await load('@gltf-transform/core');
const { ALL_EXTENSIONS } = await load('@gltf-transform/extensions');
const { dedup, flatten, join, simplify, weld } = await load('@gltf-transform/functions');
const { MeshoptSimplifier } = await load('meshoptimizer');

const triangles = 62000;
const middle = 0.084;

// places the joints by hand, read from slices of the statue. The right side holds the sword, once the statue is mirrored
const joints = {
  Hips: [null, [0, 0.50, -0.01]],
  Spine: ['Hips', [0, 0.56, -0.01]],
  Chest: ['Spine', [0, 0.645, -0.012]],
  Neck: ['Chest', [0, 0.815, -0.01]],
  Head: ['Neck', [0, 0.855, 0.01]],
  LeftCollar: ['Chest', [0.03, 0.785, -0.02]],
  LeftArm: ['LeftCollar', [0.121, 0.765, -0.035]],
  LeftForeArm: ['LeftArm', [0.158, 0.635, -0.05]],
  LeftHand: ['LeftForeArm', [0.193, 0.505, -0.022]],
  RightCollar: ['Chest', [-0.03, 0.785, -0.02]],
  RightArm: ['RightCollar', [-0.129, 0.765, -0.03]],
  RightForeArm: ['RightArm', [-0.166, 0.635, -0.018]],
  RightHand: ['RightForeArm', [-0.188, 0.515, 0.022]],
  LeftUpLeg: ['Hips', [0.052, 0.49, -0.012]],
  LeftLeg: ['LeftUpLeg', [0.093, 0.285, -0.022]],
  LeftFoot: ['LeftLeg', [0.112, 0.062, -0.062]],
  LeftToe: ['LeftFoot', [0.128, 0.018, 0]],
  RightUpLeg: ['Hips', [-0.052, 0.49, -0.005]],
  RightLeg: ['RightUpLeg', [-0.09, 0.285, 0.016]],
  RightFoot: ['RightLeg', [-0.111, 0.062, -0.012]],
  RightToe: ['RightFoot', [-0.128, 0.018, 0.055]]
};
const names = Object.keys(joints);
const place = name => joints[name][1];

// gives each bone its line and how thick the body is around it
const bones = [
  ['Hips', place('Hips'), [0, 0.45, -0.01], 0.085], ['Spine', place('Spine'), [0, 0.62, -0.01], 0.085], ['Chest', [0, 0.67, -0.012], [0, 0.76, -0.015], 0.1],
  ['Neck', place('Neck'), place('Head'), 0.055], ['Head', [0, 0.89, 0.015], [0, 0.95, 0.015], 0.055],
  ...['Left', 'Right'].flatMap(side => [
    [`${side}Arm`, place(`${side}Arm`), place(`${side}ForeArm`), 0.045], [`${side}ForeArm`, place(`${side}ForeArm`), place(`${side}Hand`), 0.036],
    [`${side}Hand`, place(`${side}Hand`), place(`${side}Hand`).map((value, axis) => value + (value - place(`${side}ForeArm`)[axis]) * 0.55), 0.03],
    [`${side}UpLeg`, [place(`${side}UpLeg`)[0], 0.44, place(`${side}UpLeg`)[2]], place(`${side}Leg`), 0.055],
    [`${side}Leg`, place(`${side}Leg`), place(`${side}Foot`), 0.036], [`${side}Foot`, place(`${side}Foot`), place(`${side}Toe`), 0.028],
    [`${side}Toe`, place(`${side}Toe`), place(`${side}Toe`).map((value, axis) => value + [0, 0, 0.035][axis]), 0.02]
  ])
];

const document = await new NodeIO().registerExtensions(ALL_EXTENSIONS).read(source);
const root = document.getRoot();
for (const primitive of root.listMeshes().flatMap(mesh => mesh.listPrimitives())) {
  ['NORMAL', 'TANGENT', 'TEXCOORD_1'].forEach(semantic => primitive.setAttribute(semantic, null));
}
await document.transform(dedup(), flatten(), join({ keepNamed: false }), weld());
const [primitive] = root.listMeshes().flatMap(mesh => mesh.listPrimitives());
const node = root.listNodes().find(item => item.getMesh());
await MeshoptSimplifier.ready;
await document.transform(simplify({ simplifier: MeshoptSimplifier, ratio: triangles * 3 / primitive.getIndices().getCount(), error: 0.01 }));
const world = node.getWorldMatrix();
const count = primitive.getAttribute('POSITION').getCount();
const places = Array.from({ length: count }, (_, i) => {
  const [x, y, z] = primitive.getAttribute('POSITION').getElement(i, []);
  const [right, up, front] = [0, 1, 2].map(axis => world[axis] * x + world[4 + axis] * y + world[8 + axis] * z + world[12 + axis]);
  return [-(right + middle), up, front];
});
const coordinates = Array.from({ length: count }, (_, i) => primitive.getAttribute('TEXCOORD_0').getElement(i, []));
const indices = [...primitive.getIndices().getArray()];
// turns the triangles around, because the mirror has turned them inside out
for (let i = 0; i < indices.length; i += 3) {
  [indices[i + 1], indices[i + 2]] = [indices[i + 2], indices[i + 1]];
}

const minus = (a, b) => a.map((value, axis) => value - b[axis]);
const dot = (a, b) => a.reduce((sum, value, axis) => sum + value * b[axis], 0);

/** Tells how far a point is from a line, and where along it. */
function measure(point, from, to) {
  const way = minus(to, from);
  const share = dot(minus(point, from), way) / dot(way, way);
  const near = Math.min(1, Math.max(0, share));
  return { share, distance: Math.hypot(...minus(point, from.map((value, axis) => value + way[axis] * near))) };
}

const [pommel, tip] = [[-0.152, 0.509, 0.012], [-0.396, 0, 0.115]];
const isSword = places.map(point => {
  const { share, distance } = measure(point, pommel, tip);
  return share > 0.34 ? distance < 0.035 && point[0] < -0.16 : share > 0.185 ? distance < 0.062 && point[0] < -0.158 : share < 0.035 && distance < 0.022;
});

/** Ties a point to the bones around it, the closest one first. */
function weigh(point) {
  const values = new Map();
  const near = bones.map(([name, from, to, thick]) => {
    // keeps the hands off the thighs, and each leg off the other one
    const isOther = (name.startsWith('Left') && point[0] < -0.012) || (name.startsWith('Right') && point[0] > 0.012);
    const isArm = /Arm|Hand/.test(name);
    const line = 0.105 + Math.max(0, 0.72 - point[1]) * 0.2;
    const isApart = isArm ? Math.abs(point[0]) < line - 0.02 : /Hips|Spine|Leg/.test(name) && point[1] < 0.66 && Math.abs(point[0]) > line + 0.03 && point[1] > 0.4;
    return [name, isOther || isApart ? 9 : measure(point, from, to).distance - thick];
  });
  const least = Math.min(...near.map(([, distance]) => distance));
  near.forEach(([name, distance]) => values.set(name, Math.exp(-(distance - least) / 0.012)));
  // lets the cloth between the legs hang from the hips, and follow both legs a little
  const cloth = Math.max(0, 1 - Math.abs(point[0]) / 0.05) * Math.min(1, Math.max(0, (point[1] - 0.22) / 0.05)) * (point[1] < 0.47 ? 1 : 0);
  if (cloth > 0) {
    const sum = [...values.values()].reduce((total, value) => total + value, 0);
    values.forEach((value, name) => values.set(name, value / sum * (1 - cloth)));
    for (const [name, share] of [['Hips', 0.5], ['LeftUpLeg', 0.25], ['RightUpLeg', 0.25]]) {
      values.set(name, (values.get(name) ?? 0) + share * cloth);
    }
  }
  const total = [...values.values()].reduce((sum, value) => sum + value, 0);
  return names.map(name => (values.get(name) ?? 0) / total);
}

// joins the corners of one place, and mixes the weights with those around, so that no plate tears at a joint
const keys = new Map();
const spot = places.map(point => {
  const key = point.map(value => value.toFixed(5)).join();
  return keys.get(key) ?? (keys.set(key, keys.size), keys.size - 1);
});
const around = Array.from({ length: keys.size }, () => new Set());
for (let i = 0; i < indices.length; i += 3) {
  const [a, b, c] = [spot[indices[i]], spot[indices[i + 1]], spot[indices[i + 2]]];
  [[a, b], [b, c], [c, a]].forEach(([from, to]) => around[from].add(to) && around[to].add(from));
}
let weights = Array.from({ length: keys.size });
places.forEach((point, i) => weights[spot[i]] ??= weigh(point));
for (let round = 0; round < 6; round++) {
  weights = weights.map((own, i) => own.map((value, k) => {
    const others = [...around[i]];
    return others.length === 0 ? value : value * 0.5 + others.reduce((sum, other) => sum + weights[other][k], 0) / others.length * 0.5;
  }));
}

const result = new Document();
const buffer = result.createBuffer();
const old = primitive.getMaterial();
const copy = texture => result.createTexture().setMimeType(texture.getMimeType()).setImage(texture.getImage());
const makeMaterial = name => result.createMaterial(name).setMetallicFactor(old.getMetallicFactor()).setRoughnessFactor(old.getRoughnessFactor())
  .setBaseColorTexture(copyOnce('color', old.getBaseColorTexture())).setNormalTexture(copyOnce('normal', old.getNormalTexture()))
  .setMetallicRoughnessTexture(copyOnce('surface', old.getMetallicRoughnessTexture()));
const copies = new Map();
function copyOnce(key, texture) {
  copies.has(key) || copies.set(key, copy(texture));
  return copies.get(key);
}
const scene = result.createScene();
const nodes = new Map(names.map(name => [name, result.createNode(name)]));
for (const [name, [parent, at]] of Object.entries(joints)) {
  nodes.get(name).setTranslation(parent ? minus(at, place(parent)) : at);
  parent ? nodes.get(parent).addChild(nodes.get(name)) : scene.addChild(nodes.get(name));
}
const store = (type, array) => result.createAccessor().setType(type).setArray(array).setBuffer(buffer);
const skin = result.createSkin().setInverseBindMatrices(store('MAT4', new Float32Array(names.flatMap(name => {
  const [x, y, z] = place(name);
  return [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, -x, -y, -z, 1];
}))));
names.forEach(name => skin.addJoint(nodes.get(name)));

const normals = Array.from({ length: keys.size }, () => [0, 0, 0]);
for (let i = 0; i < indices.length; i += 3) {
  const [a, b, c] = [0, 1, 2].map(k => places[indices[i + k]]);
  const [u, v] = [minus(b, a), minus(c, a)];
  const cross = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
  [0, 1, 2].forEach(k => normals[spot[indices[i + k]]].forEach((_, axis, sum) => sum[axis] += cross[axis]));
}

// drops the crumbs of the handle that the cut has left in the air around the fist
const group = Array.from({ length: keys.size }, (_, i) => i);
const find = i => group[i] === i ? i : group[i] = find(group[i]);
const bodyTriangles = Array.from({ length: indices.length / 3 }, (_, i) => indices.slice(i * 3, i * 3 + 3)).filter(corners => !corners.every(corner => isSword[corner]));
bodyTriangles.forEach(([a, b, c]) => [b, c].forEach(corner => group[find(spot[corner])] = find(spot[a])));
const sizes = new Map();
bodyTriangles.forEach(([a]) => sizes.set(find(spot[a]), (sizes.get(find(spot[a])) ?? 0) + 1));
const isCrumb = corner => sizes.get(find(spot[corner])) < 400 && measure(places[corner], pommel, tip).distance < 0.06;

function addPart(name, isPart) {
  const known = new Map();
  const part = [];
  for (let i = 0; i < indices.length; i += 3) {
    const corners = indices.slice(i, i + 3);
    if (corners.every(corner => isSword[corner]) === isPart && (isPart || !isCrumb(corners[0]))) {
      corners.forEach(corner => part.push(known.get(corner) ?? (known.set(corner, known.size), known.size - 1)));
    }
  }
  const corners = [...known.keys()];
  const shape = result.createPrimitive().setMaterial(makeMaterial(name)).setIndices(store('SCALAR', new Uint16Array(part)))
    .setAttribute('POSITION', store('VEC3', new Float32Array(corners.flatMap(i => places[i]))))
    .setAttribute('NORMAL', store('VEC3', new Float32Array(corners.flatMap(i => {
      const size = Math.hypot(...normals[spot[i]]) || 1;
      return normals[spot[i]].map(value => value / size);
    }))))
    .setAttribute('TEXCOORD_0', store('VEC2', new Float32Array(corners.flatMap(i => coordinates[i]))));
  const holder = result.createNode(name).setMesh(result.createMesh(name).addPrimitive(shape));
  if (!isPart) {
    const best = corners.map(i => weights[spot[i]].map((value, k) => [value, k]).sort((a, b) => b[0] - a[0]).slice(0, 4));
    const sums = best.map(list => list.reduce((sum, [value]) => sum + value, 0));
    shape.setAttribute('JOINTS_0', store('VEC4', new Uint8Array(best.flatMap(list => list.map(([, k]) => k)))));
    shape.setAttribute('WEIGHTS_0', store('VEC4', new Float32Array(best.flatMap((list, i) => list.map(([value]) => value / sums[i])))));
    holder.setSkin(skin);
  }
  scene.addChild(holder);
  console.log(`${name}: ${part.length / 3} triangles, ${corners.length} corners`);
}
addPart('Body', false);
addPart('Sword', true);
await new NodeIO().write(target, result);
