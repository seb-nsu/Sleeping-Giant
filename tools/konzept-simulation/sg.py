import math, random, statistics as st
P=dict(C=120, base_lo=10, base_hi=50, pull=0.08, hack_noise=0.5, drill_noise=2.5, cart_noise=0.4,
       hack_gold=1.0, drill_gold=4.0, mult=(1.0,1.5,2.5,4.0), cart_cap=20, cart_trip=8,
       twitch_loss=0.5, evac=12, run=480, spike_p=0.02, spike=(5,15), drills=3, hacks=2, carts=2)
def phase(u): return 0 if u<40 else 1 if u<65 else 2 if u<85 else 3
def run(strat, seed, p=P):
    r=random.Random(seed); u=15; unsec=0; sec=0; lost=0; woke=False; crossed=set()
    carts=[0]*p['carts']  # time until cart back
    t=0
    while t<p['run']:
        base=p['base_lo']+(p['base_hi']-p['base_lo'])*(1-math.cos(2*math.pi*t/p['C']))/2
        ph=phase(u)
        # perceived phase with lag/noise
        perc=phase(u+r.uniform(-6,6))
        drills=p['drills'] if strat(perc,t) else 0
        noise=p['hacks']*p['hack_noise']+drills*p['drill_noise']
        gold=(p['hacks']*p['hack_gold']+drills*p['drill_gold'])*p['mult'][ph]
        unsec+=gold
        moving=0
        for i in range(len(carts)):
            if carts[i]<=0 and unsec>0:
                load=min(p['cart_cap'],unsec); unsec-=load; sec+=load; carts[i]=p['cart_trip']
            if carts[i]>0: carts[i]-=1; moving+=1
        noise+=moving*p['cart_noise']
        if r.random()<p['spike_p']: noise+=r.uniform(*p['spike'])
        u+=noise-p['pull']*(u-base)
        for th in (60,80):
            if u>=th and th not in crossed:
                crossed.add(th); l=unsec*p['twitch_loss']; unsec-=l; lost+=l
            if u<th-15: crossed.discard(th)
        t+=1
        if u>=100: woke=True; break
    # evacuation
    cap=sum(p['cart_cap'] for _ in carts)*max(1,p['evac']//p['cart_trip'])
    save=min(unsec,cap); sec+=save; lost+=unsec-save
    return sec/(t/60), woke, t
S={'vorsichtig':lambda ph,t:ph==0,
   'phasenleser':lambda ph,t:ph<=2,
   'gierig_blind':lambda ph,t:True,
   'traum_stopp':lambda ph,t:ph<=1}
def report(p=P,label=''):
    res={}
    for k,f in S.items():
        rs=[run(f,s,p) for s in range(400)]
        res[k]=(st.mean(x[0] for x in rs),100*sum(x[1] for x in rs)/len(rs),st.mean(x[2] for x in rs))
    best=max(v[0] for v in res.values())
    print(label)
    for k,v in res.items(): print(f"  {k:13s} Gold/min {v[0]:6.1f} ({100*v[0]/best:3.0f} %)  Erwachen {v[1]:4.0f} %  Dauer {v[2]/60:4.1f} min")
report(label='Startwerte Brom')
q=dict(P,C=60,base_hi=60); report(q,'Ilse (Zyklus 60 s, unruhiger)')
