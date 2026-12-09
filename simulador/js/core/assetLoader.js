import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';

const loader = new GLTFLoader();
const cache = new Map();

function loadCachedGLB(url) {
  if (!cache.has(url)) {
    cache.set(url, new Promise((resolve, reject) => loader.load(url, resolve, undefined, reject)));
  }
  return cache.get(url);
}

/**
 * Permite substituir qualquer equipamento procedural (caminhão, empilhadeira, CNC, robô 4.0)
 * por um modelo .glb realista configurado em simulador/plant.json -> modelosCustom.
 * Mantém automaticamente o modelo procedural detalhado quando url for null/ausente.
 */
export function tryMountCustomGLB(parentGroup, url, options = {}) {
  if (!url) return;
  const {
    targetHeight = null,
    targetMaxDim = null,
    pos = [0, 0, 0],
    rotY = 0,
    fallbackGroup = null
  } = options;

  loadCachedGLB(url)
    .then((gltf) => {
      const model = gltf.scene.clone(true);
      model.traverse((n) => {
        if (n.isMesh) {
          n.castShadow = true;
          n.receiveShadow = true;
        }
      });

      const box = new THREE.Box3().setFromObject(model);
      const size = box.getSize(new THREE.Vector3());
      const center = box.getCenter(new THREE.Vector3());

      let scale = 1;
      if (targetHeight && size.y > 0.001) {
        scale = targetHeight / size.y;
      } else if (targetMaxDim) {
        const maxD = Math.max(size.x, size.y, size.z);
        if (maxD > 0.001) scale = targetMaxDim / maxD;
      }

      model.scale.setScalar(scale);
      model.position.set(
        pos[0] - center.x * scale,
        pos[1] - box.min.y * scale,
        pos[2] - center.z * scale
      );
      model.rotation.y = rotY;

      if (fallbackGroup) fallbackGroup.visible = false;
      parentGroup.add(model);
    })
    .catch((err) => {
      console.warn(`[PraxisVirtual] Modelo customizado "${url}" indisponível; mantendo versão procedural:`, err);
    });
}
