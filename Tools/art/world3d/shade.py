"""The light of each place, painted into the ground and the buildings: dusk round the burning village, deep green in the river forest, ash by the volcano, a low warm sun in the desert, gold on the capital."""
import numpy as np
ss=lambda t:(lambda q:q*q*(3-2*q))(np.clip(t,0,1))
def shade(c,x,y):
    """c: linear rgb (..., 3)"""
    def dim(c,k,rgb):return c*(1-k[...,None]*np.array(rgb))
    r=lambda a,b,sx=1:np.hypot((x-a)/sx,y-b)
    c=dim(c,ss((3.3-r(-2.6,10.8))/2.5),(.50,.56,.48))
    c=dim(c,ss((6.4-r(24.0,-13.4,1.15))/2.8),(.58,.40,.48))
    a=ss((4.6-r(-19.4,7.6))/2.6)[...,None];g=c.mean(-1,keepdims=True);c=c*(1-.6*a)+g*np.array((.62,.52,.50))*.6*a
    c=dim(c,ss((4.6-r(9.8,2.0,1.12))/2.5),(.34,.22,.22))
    k=ss((7.4-r(-1.2,.9,1.6))/2.8)[...,None];c=c*(1+k*np.array((.10,.0,-.16)))
    k=np.exp(-(r(-12.2,5.3)/1.5)**2)[...,None];return c*(1+k*np.array((.30,.18,.0)))
