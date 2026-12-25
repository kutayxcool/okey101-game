"""Elmas Yıldızı ve Keno'nun düz zeminleri."""
exec(open(__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)),'zemin.py'),encoding='utf-8').read().split("i=grad('2C6CB8'")[0])
i=grad('6A2AE0','0A0428',cy=-.15); i=rays(i,'FF6AE8',26,.10,-.15); i=rays(i,'5AC8FF',13,.07,-.15,ph=1.2); i=bokeh(i,['FFFFFF','FFD24A','FF7AE0','6AE0FF'],90,(3,16),.40,5)
g=np.random.RandomState(3)
for k in range(46):
    cx,cy,s=g.uniform(0,W),g.uniform(0,H),g.uniform(5,22); dx,dy=np.abs(x-cx),np.abs(y-cy); i=i+hx(['FFFFFF','FFE8A0','C8F0FF'][k%3])*(np.exp(-(dx*dy)/(s*1.2))*np.exp(-(dx+dy)/s*1.1)*.9)[...,None]
save('b28',vig(i,.45))
i=grad('1E5AE0','050A2E',cy=-.7,r=1.5); i=rays(i,'6AB8FF',18,.10,-1.2)
fl=np.clip((v-.42)/.58,0,1); i=i*(1-.35*(fl>0))[...,None]; p=np.clip(.03/(np.abs(((u/(.28+fl*1.1))*7)%1-.5)+.02),0,1)*fl+np.clip(.03/(np.abs((1/(fl+.12)*2.2)%1-.5)+.02),0,1)*fl; i+=hx('3AA0FF')*(p*.28)[...,None]
i=bokeh(i,['FFD24A','6AE0FF','FF6AB8','8AFF9A'],54,(8,34),.26,7,.62); save('b31',vig(i,.5))
