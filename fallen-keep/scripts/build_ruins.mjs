// Makes the light copies of the ruins that the game draws. An original has two million triangles and is too large for git.
// The result is in git, so this script only runs again to change a size or to add a ruin:
//   npm install --prefix <packages> @gltf-transform/core@4 @gltf-transform/extensions@4 @gltf-transform/functions@4 meshoptimizer sharp
//   node fallen-keep/scripts/build_ruins.mjs <packages> <original .glb> <name in the game> <triangles> [<folder of the assets, or Ruins>]

import fs from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, source, name, triangles, home = 'Ruins'] = process.argv.slice(2);
const require = createRequire(path.join(path.resolve(packages), 'package.json'));
const load = async id => {
  const module = await import(pathToFileURL(require.resolve(id)));
  return module.default?.Document || module.default?.weld || module.default?.MeshoptSimplifier ? module.default : module;
};
const { Document, NodeIO } = await load('@gltf-transform/core');
const { ALL_EXTENSIONS } = await load('@gltf-transform/extensions');
const { dedup, join, metalRough, simplify, weld } = await load('@gltf-transform/functions');
const { MeshoptSimplifier } = await load('meshoptimizer');
const sharp = require('sharp');

// is the most corners that one part can have in the reader of the game
const mostVertices = 65000;

const document = await new NodeIO().registerExtensions(ALL_EXTENSIONS).read(source);
const root = document.getRoot();
for (const primitive of root.listMeshes().flatMap(mesh => mesh.listPrimitives())) {
  // drops the normals too, because corners that differ by their normal only would keep the triangles apart
  ['NORMAL', 'TANGENT', 'TEXCOORD_1', 'TEXCOORD_2'].forEach(semantic => primitive.setAttribute(semantic, null));
}

// knows the older way to describe a surface too, which the throne has
await document.transform(metalRough());

const count = () => root.listMeshes().flatMap(mesh => mesh.listPrimitives()).reduce((sum, primitive) => sum + primitive.getIndices().getCount() / 3, 0);
await document.transform(dedup({ propertyTypes: ['Material', 'Mesh'] }), join({ keepNamed: false }), weld());
const before = count();
await MeshoptSimplifier.ready;
await document.transform(simplify({ simplifier: MeshoptSimplifier, ratio: triangles / before, error: 0.01 }));

const node = root.listNodes().find(item => item.getMesh());
const [primitive] = node.getMesh().listPrimitives();
const world = node.getWorldMatrix();
const positions = primitive.getAttribute('POSITION').getArray();
const coordinates = primitive.getAttribute('TEXCOORD_0').getArray();
const indices = primitive.getIndices().getArray();
const places = new Float32Array(positions.length);
for (let i = 0; i < positions.length; i += 3) {
  const [x, y, z] = positions.subarray(i, i + 3);
  for (let axis = 0; axis < 3; axis++) {
    places[i + axis] = world[axis] * x + world[4 + axis] * y + world[8 + axis] * z + world[12 + axis];
  }
}

/** Gives each corner the mean direction of the triangles around its place, on both sides of a seam of the image. */
function computeNormals() {
  const sums = new Map();
  const keys = Array.from({ length: places.length / 3 }, (_, i) => `${places[i * 3]},${places[i * 3 + 1]},${places[i * 3 + 2]}`);
  for (let i = 0; i < indices.length; i += 3) {
    const [a, b, c] = [indices[i] * 3, indices[i + 1] * 3, indices[i + 2] * 3];
    const [u, v] = [b, c].map(corner => [0, 1, 2].map(axis => places[corner + axis] - places[a + axis]));
    const cross = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
    for (const corner of [a, b, c]) {
      const sum = sums.get(keys[corner / 3]) ?? [0, 0, 0];
      sums.set(keys[corner / 3], sum.map((value, axis) => value + cross[axis]));
    }
  }
  return keys.map(key => {
    const sum = sums.get(key) ?? [0, 1, 0];
    const length = Math.hypot(...sum);
    return length > 0 ? sum.map(value => value / length) : [0, 1, 0];
  });
}

const normals = computeNormals();
const result = new Document();
const buffer = result.createBuffer();
const old = primitive.getMaterial();
const material = result.createMaterial(name).setMetallicFactor(old.getMetallicFactor()).setRoughnessFactor(old.getRoughnessFactor());
const encode = async (texture, size, change = image => image) => {
  const image = change(sharp(texture.getImage()).removeAlpha().resize(size, size, { fit: 'inside', withoutEnlargement: true }));
  return result.createTexture().setMimeType('image/jpeg').setImage(await image.jpeg({ quality: 88, chromaSubsampling: '4:4:4', mozjpeg: true }).toBuffer());
};
material.setBaseColorTexture(await encode(old.getBaseColorTexture(), 4096));
material.setNormalTexture(await encode(old.getNormalTexture(), 2048));
// fills the red, which these files leave empty and which the game reads as the light that reaches a corner
material.setMetallicRoughnessTexture(await encode(old.getMetallicRoughnessTexture(), 1024, image => image.linear([0, 1, 1], [255, 0, 0])));

const scene = result.createScene();
for (let first = 0; first < indices.length;) {
  const known = new Map();
  const part = [];
  for (; first < indices.length && known.size < mostVertices - 3; first += 3) {
    for (const index of indices.subarray(first, first + 3)) {
      if (!known.has(index)) {
        known.set(index, known.size);
      }
      part.push(known.get(index));
    }
  }
  const corners = [...known.keys()];
  const store = (type, values) => result.createAccessor().setType(type).setArray(new Float32Array(values)).setBuffer(buffer);
  scene.addChild(result.createNode(name).setMesh(result.createMesh(name).addPrimitive(result.createPrimitive().setMaterial(material)
    .setAttribute('POSITION', store('VEC3', corners.flatMap(i => [...places.subarray(i * 3, i * 3 + 3)])))
    .setAttribute('NORMAL', store('VEC3', corners.flatMap(i => normals[i])))
    .setAttribute('TEXCOORD_0', store('VEC2', corners.flatMap(i => [...coordinates.subarray(i * 2, i * 2 + 2)])))
    .setIndices(result.createAccessor().setType('SCALAR').setArray(new Uint16Array(part)).setBuffer(buffer)))));
}

const target = path.join(import.meta.dirname, `../src/FallenKeep/Assets/${home}/${name}.glb`);
fs.mkdirSync(path.dirname(target), { recursive: true });
await new NodeIO().write(target, result);
console.log(`${name}: ${before} to ${count()} triangles, ${places.length / 3} corners, ${(fs.statSync(target).size / 1e6).toFixed(1)} MB`);
