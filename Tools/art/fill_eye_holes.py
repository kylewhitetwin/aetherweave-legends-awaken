#!/usr/bin/env python3
"""Fill eye whites and glints that background removal cut out of the chibi poses.
Each entry is the hole's box (x, y, w, h); only see-through pixels in it change.
Run from the repo root. Running it twice is harmless."""
import cv2, numpy as np
ROOT = 'Assets/Aetherweave/Resources/BattleSprites/'
WHITE = (246, 251, 254)      # B, G, R: the white already in his eyes
GLINT = (255, 255, 255)
HOLES = {
 'rowan_chibi': {
  'idle':     [(548, 364, 12, 12, GLINT), (573, 379, 25, 39, WHITE)],
  'windup':   [(505, 422, 12, 12, GLINT)],
  'strike':   [(498, 389, 14, 13, GLINT)],
  'skill':    [(619, 395, 10, 37, WHITE)],
  'ultimate': [(483, 448, 26, 49, WHITE)],
  'victory':  [(542, 379, 28, 46, WHITE)],
 },
 'brannoc_chibi': {
  'downed': [(448, 661, 8, 6, GLINT)],
  'entrance': [(444, 302, 10, 10, GLINT), (458, 338, 7, 4, GLINT)],
  'guard': [(579, 464, 9, 8, GLINT)],
  'hurt': [(337, 267, 7, 6, GLINT)],
  'idle': [(648, 332, 7, 7, GLINT), (548, 348, 9, 8, GLINT)],
  'strike': [(539, 482, 10, 8, GLINT), (431, 518, 11, 9, GLINT)],
  'ultimate': [(389, 122, 12, 6, GLINT)],
  'victory': [(521, 161, 10, 12, GLINT), (373, 260, 8, 9, GLINT), (493, 268, 13, 11, GLINT), (503, 289, 14, 15, GLINT)],
  'windup': [(393, 467, 9, 7, GLINT)],
 },
 'ev_quetzal_chibi': {
  'idle': [(299, 199, 14, 11, GLINT)],
 },
 'moth_acolyte_chibi': {
  'idle': [(385, 478, 19, 17, GLINT)],
 },
 'nilo_chibi': {
  'hurt': [(493, 192, 13, 12, GLINT)],
  'strike': [(404, 270, 12, 10, GLINT)],
 },
 'tzayul_chibi': {
  'windup': [(482, 250, 12, 10, GLINT)],
 },
}
for hero, poses in HOLES.items():
    for pose, boxes in poses.items():
        path = f'{ROOT}{hero}/{pose}.png'
        a = cv2.imread(path, cv2.IMREAD_UNCHANGED); n = 0
        for x, y, w, h, col in boxes:
            c = a[y-1:y+h+1, x-1:x+w+1]; m = c[..., 3] < 255
            al = c[..., 3:4].astype(np.float32) / 255
            mix = c[..., :3] * al + np.array(col, np.float32) * (1 - al)
            c[..., :3][m] = np.round(mix[m]); c[..., 3][m] = 255; n += int(m.sum())
        if n: cv2.imwrite(path, a)
        print(hero, pose, n, 'pixels filled')
