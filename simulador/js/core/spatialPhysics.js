// Motor Espacial Modular de Colisões (AABB 2D + Walkable Zones de plant.json)

export function createSpatialPhysics(walkableZones = []) {
  const zones = Array.isArray(walkableZones) && walkableZones.length
    ? walkableZones
    : [
        { id: 'Default_Office', minX: -19.55, maxX: -6.45, minZ: -21.05, maxZ: -11.9 },
        { id: 'Default_Plant', minX: -33.55, maxX: 33.55, minZ: -12.6, maxZ: 22.05 }
      ];

  const colliders = [];

  function setWalkableZones(newZones) {
    if (Array.isArray(newZones) && newZones.length) {
      zones.length = 0;
      newZones.forEach((z) => zones.push(z));
    }
  }

  function addCollider(id, x, z, width, depth, active = true) {
    const col = {
      id,
      minX: x - width / 2,
      maxX: x + width / 2,
      minZ: z - depth / 2,
      maxZ: z + depth / 2,
      active
    };
    colliders.push(col);
    return col;
  }

  function isInsideWalkable(x, z) {
    for (const zDef of zones) {
      if (x >= zDef.minX && x <= zDef.maxX && z >= zDef.minZ && z <= zDef.maxZ) {
        return true;
      }
    }
    return false;
  }

  /**
   * Retorna { blocked, reason, colliderId } indicando se o ponto está livre ou bloqueado.
   */
  function checkCollision(x, z, radius = 0.42) {
    if (!isInsideWalkable(x, z)) {
      return { blocked: true, reason: 'boundary', colliderId: 'Campus_Boundary' };
    }
    for (const c of colliders) {
      if (!c.active) continue;
      if (x + radius > c.minX && x - radius < c.maxX && z + radius > c.minZ && z - radius < c.maxZ) {
        return { blocked: true, reason: 'collider', colliderId: c.id };
      }
    }
    return { blocked: false, reason: null, colliderId: null };
  }

  return {
    zones,
    colliders,
    setWalkableZones,
    addCollider,
    isInsideWalkable,
    checkCollision
  };
}
