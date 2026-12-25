// Takes the spear and the shield off the back of the Viking, and leaves out the bones that move nothing of their own. Then build_foes.mjs gives him the moves:
//   npm install --prefix <packages> @gltf-transform/core@4 @gltf-transform/extensions@4 three@0.180.0 sharp
//   node fallen-keep/scripts/split_viking.mjs <packages> <original .glb> <split .glb>
//   node fallen-keep/scripts/build_foes.mjs <packages> <split .glb> viking

import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const [packages, source, target] = process.argv.slice(2);
const require = createRequire(path.join(path.resolve(packages), 'package.json'));
const load = id => import(pathToFileURL(require.resolve(id)));
const { NodeIO } = await load('@gltf-transform/core');
const { ALL_EXTENSIONS } = await load('@gltf-transform/extensions');

const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const document = await io.read(source);
const root = document.getRoot();
const [skin] = root.listSkins();
const joints = skin.listJoints();

// gives the skin of a helper bone to its parent, because the game draws 60 bones at the most
const isHelper = joint => /^ik_|_twist_/.test(joint.getName());
const kept = joints.filter(joint => !isHelper(joint));
const newIndex = joints.map(joint => {
  while (isHelper(joint)) {
    joint = joint.getParentNode();
  }
  return kept.indexOf(joint);
});
const binds = skin.getInverseBindMatrices();
const newBinds = kept.flatMap(joint => binds.getElement(joints.indexOf(joint), []));
joints.filter(isHelper).forEach(joint => skin.removeJoint(joint));
binds.setArray(new Float32Array(newBinds));
for (const primitive of root.listMeshes().flatMap(mesh => mesh.listPrimitives())) {
  const joint = primitive.getAttribute('JOINTS_0');
  joint.setArray(joint.getArray().map(index => newIndex[index]));
}

const kit = root.listNodes().find(node => node.getMesh()?.getName().startsWith('Kit'));
const [primitive] = kit.getMesh().listPrimitives();
const position = primitive.getAttribute('POSITION');
const indices = primitive.getIndices().getArray();

// joins the corners that touch, to find the separate pieces
const links = [];
const first = new Map();
for (let i = 0; i < position.getCount(); i++) {
  const key = position.getElement(i, []).map(value => value.toFixed(3)).join();
  first.has(key) || first.set(key, i);
  links.push(first.get(key));
}
const find = i => { while (links[i] !== i) { i = links[i] = links[links[i]]; } return i; };
for (let i = 0; i < indices.length; i += 3) {
  links[find(indices[i])] = find(indices[i + 1]);
  links[find(indices[i])] = find(indices[i + 2]);
}
const bounds = new Map();
for (let i = 0; i < position.getCount(); i++) {
  const place = position.getElement(i, []);
  const box = bounds.get(find(i)) ?? { low: [...place], high: [...place] };
  place.forEach((value, k) => { box.low[k] = Math.min(box.low[k], value); box.high[k] = Math.max(box.high[k], value); });
  bounds.set(find(i), box);
}

// knows the pieces by their place behind the back: the spear goes over the head, and the shield covers the shoulders
const getPart = ({ low, high }) => high[2] > -18.5 ? 'Kit' : high[1] > 186 || low[1] < 60 ? 'Sword' : 'Shield';
const triangles = { Kit: [], Sword: [], Shield: [] };
for (let i = 0; i < indices.length; i += 3) {
  triangles[getPart(bounds.get(find(indices[i])))].push(indices[i], indices[i + 1], indices[i + 2]);
}
for (const [name, list] of Object.entries(triangles)) {
  const corners = [...new Set(list)];
  const order = new Map(corners.map((corner, i) => [corner, i]));
  const part = document.createPrimitive().setMaterial(primitive.getMaterial())
    .setIndices(document.createAccessor().setType('SCALAR').setArray(new Uint16Array(list.map(corner => order.get(corner)))));
  for (const semantic of primitive.listSemantics()) {
    const old = primitive.getAttribute(semantic);
    part.setAttribute(semantic, document.createAccessor().setType(old.getType())
      .setArray(new (old.getArray().constructor)(corners.flatMap(corner => old.getElement(corner, [])))));
  }
  const node = document.createNode(name).setMesh(document.createMesh(name).addPrimitive(part));
  if (name === 'Kit') {
    kit.getParentNode().addChild(node);
    node.setSkin(skin);
  } else {
    // stands in the space of the skin, whose size the bones have
    root.listScenes()[0].addChild(node);
    node.setMatrix(kept[0].getWorldMatrix());
  }
  console.log(name, corners.length, 'corners,', list.length / 3, 'triangles');
}
kit.dispose();
await io.write(target, document);
