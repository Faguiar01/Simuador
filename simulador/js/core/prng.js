/**
 * Gerador Pseudoaleatório Determinístico (xmur3 + Mulberry32)
 * Garante reprodutibilidade científica por `seed` de equipe/cenário e
 * unicidade anti-cola por código individual (A1–A5) na Auditoria B5_AUDIT.
 */

export function xmur3(str) {
  let h = 1779033703 ^ str.length;
  for (let i = 0; i < str.length; i++) {
    h = Math.imul(h ^ str.charCodeAt(i), 3432918353);
    h = (h << 13) | (h >>> 19);
  }
  return function nextSeed() {
    h = Math.imul(h ^ (h >>> 16), 2246822507);
    h = Math.imul(h ^ (h >>> 13), 3266489909);
    return (h ^= h >>> 16) >>> 0;
  };
}

export function mulberry32(seedInt) {
  let a = seedInt >>> 0;
  return function rand() {
    a |= 0;
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export function createSeededRNG(seedString = 'PRAXISVIRTUAL_2027') {
  const seeder = xmur3(String(seedString));
  const raw = mulberry32(seeder());

  return {
    seed: String(seedString),
    next: raw,
    range(min, max) {
      return min + raw() * (max - min);
    },
    bernoulli(prob) {
      return raw() < Math.max(0, Math.min(1, prob));
    },
    exponential(mean) {
      const u = Math.max(1e-7, 1 - raw());
      return -Math.log(u) * Math.max(0.01, mean);
    },
    normal(mean = 0, std = 1) {
      const u1 = Math.max(1e-7, raw());
      const u2 = raw();
      const z0 = Math.sqrt(-2.0 * Math.log(u1)) * Math.cos(2.0 * Math.PI * u2);
      return mean + z0 * std;
    },
    pick(arr) {
      if (!arr || !arr.length) return null;
      return arr[Math.floor(raw() * arr.length)];
    }
  };
}
