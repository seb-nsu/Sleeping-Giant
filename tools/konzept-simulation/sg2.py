import math, random, statistics as st
from sg import phase
P=dict(C=120, base_lo=10, base_hi=50, pull=0.10, hack_noise=0.3, drill_noise=1.2, cart_noise=0.3,
       hack_gold=1.0, drill_gold=4.0, mult=(1.0,1.5,2.5,4.0), cart_cap=20, cart_trip=8,
       twitch_loss=0.5, evac=12, run=480, spike_p=0.02, spike=(5,15), drills=3, hacks=2, carts=3, overhead=60)
def run(th, seed, p):
    r=random.Random(seed); u=15; unsec=0; sec=0; woke=False; crossed=set(); carts=[0]*p['carts']; t=0
    while t<p['run']:
        base=p['base_lo']+(p['base_hi']-p['base_lo'])*(1-math.cos(2*math.pi*t/p['C']))/2
        ph=phase(u); perc=u+r.uniform(-6,6)
        drills=p['drills'] if perc<th else 0
        noise=p['hacks']*p['hack_noise']+drills*p['drill_noise']
        unsec+=(p['hacks']*p['hack_gold']+drills*p['drill_gold'])*p['mult'][ph]
        moving=0
        for i in range(len(carts)):
            if carts[i]<=0 and unsec>0:
                load=min(p['cart_cap'],unsec); unsec-=load; sec+=load; carts[i]=p['cart_trip']
            if carts[i]>0: carts[i]-=1; moving+=1
        noise+=moving*p['cart_noise']
        if r.random()<p['spike_p']: noise+=r.uniform(*p['spike'])
        u+=noise-p['pull']*(u-base)
        for x in (60,80):
            if u>=x and x not in crossed: crossed.add(x); unsec*=1-p['twitch_loss']
            if u<x-15: crossed.discard(x)
        t+=1
        if u>=100: woke=True; break
    cap=p['carts']*p['cart_cap']*max(1,p['evac']//p['cart_trip']); sec+=min(unsec,cap)
    return sec/((t+p['overhead'])/60), woke
def scan(p,label):
    rows=[]
    for th in range(30,101,5):
        rs=[run(th,s,p) for s in range(300)]
        rows.append((th,st.mean(x[0] for x in rs),100*sum(x[1] for x in rs)/len(rs)))
    b=max(rows,key=lambda r:r[1])
    safe=[r for r in rows if r[0]==40][0]; greedy=[r for r in rows if r[0]==100][0]
    print(f"{label}: Optimum Schwelle {b[0]} ({b[1]:.0f} Gold/min, Erwachen {b[2]:.0f} %) | vorsichtig(40) {100*safe[1]/b[1]:.0f} % | blind(100) {100*greedy[1]/b[1]:.0f} %, Erwachen {greedy[2]:.0f} %")
    return rows
if __name__=='__main__':
    for dn in (0.8,1.2,1.6):
        for cn in (2,3):
            scan(dict(P,drill_noise=dn,carts=cn),f"Bohrerlaerm {dn} Wagen {cn}")
