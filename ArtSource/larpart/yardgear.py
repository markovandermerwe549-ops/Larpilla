"""Things for the training yard that move: the bell."""
import sys, numpy as np
from . import gameprops as GP
from .gameprops import root, ball, ring, lathe, RED, INK
from .fishgear import circle
G = {}; NC = dict(collide=False)
def prop(key):
    def d(f): G[key] = (f, {}); return f
    return d

@prop('training_bell')
def _(p):
    """A brass bell with a rope to slap. It hangs from its pivot and swings about it."""
    k = root(p, 'bell'); b = '#f0b83a'; lathe(k, [(.001, -.046), (.026, -.048), (.050, -.060), (.064, -.092), (.071, -.140), (.080, -.196), (.098, -.240), (.122, -.268), (.134, -.284), (.136, -.296), (.126, -.298)], 'gold', 18, two=False, tint=b); lathe(k, [(.126, -.298), (.112, -.282), (.090, -.250), (.070, -.196), (.060, -.120), (.001, -.066)], 'gold', 18, two=False, tint='#a8741c')
    [ring(k, circle((0, 0, z), r, (0, 0, 1), 19), .0036, 'gold', 4, tint='#ffd873') for z, r in ((-.150, .0735), (-.290, .1360))]; ring(k, circle((0, 0, -.022), .021, (0, 1, 0), 11), .0062, 'gold', 5, tint=b)
    ball(k, (0, 0, -.288), .026, 'steel', (8, 5), tint='#6a7480'); k.tube([(0, 0, -.07), (0, 0, -.285)], .005, 'steel', 6, tint='#6a7480', **NC); k.tube([(0, 0, -.30), (.004, 0, -.34), (-.003, 0, -.385)], .0075, 'rope', 7, tint='#e8d2a0', **NC); ball(k, (0, 0, -.408), .031, 'planks', (10, 7), tint=RED); ring(k, circle((0, 0, -.380), .011, (0, 0, 1), 11), .0050, 'rope', 5, tint='#e8d2a0')

if __name__ == '__main__': GP.G.clear(); GP.G.update(G); src = open(GP.__file__).read(); i = src.index("if __name__ == '__main__':"); exec(compile(src[i:], GP.__file__, 'exec'), {**vars(GP), '__name__': '__main__', '__package__': 'larpart'})
