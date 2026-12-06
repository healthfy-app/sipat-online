function c(t,s,o){if(!t)return[];const i=t.unitSectors;return t.sectors.filter(n=>n.id===o||s!==null&&n.isActive&&(!i||i.some(e=>e.unitId===s&&e.sectorId===n.id)))}export{c as s};
