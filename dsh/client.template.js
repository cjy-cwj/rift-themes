// Runs entirely inside DeepSeek Harness's supported web module loader.
window.__ModuleLoader__.load({
  id: 'dsh-rift-tide',
  factory: () => {
    'use strict'
    const STYLE = `@@CSS@@`
    const ACTOR = `@@ACTOR@@`
    const HERO = '[data-conversation-content][data-content-phase="hero"]:not([data-conversation-variant="embedded"])'

    function mount() {
      const style = document.createElement('style')
      style.dataset.riftSheet = ''
      style.textContent = STYLE
      document.head.append(style)
      const root = document.body
      root.setAttribute('data-rift-tide', '')
      const entries = new Map()
      let tick = 0
      let disposed = false

      function scene(host) {
        const ocean = document.createElement('div')
        ocean.setAttribute('aria-hidden', 'true')
        ocean.setAttribute('data-rift-ocean', '')
        const actor = document.createElement('div')
        actor.setAttribute('data-rift-actor','')
        // Closed, bundled illustration. No session values or user-provided markup.
        actor.innerHTML = ACTOR
        ocean.append(actor)
        const ns = 'http://www.w3.org/2000/svg'
        const shoal = document.createElementNS(ns,'svg')
        shoal.setAttribute('viewBox','0 0 218 91')
        shoal.setAttribute('data-rift-shoal','')
        shoal.setAttribute('fill','currentColor')
        for (const [x,y,s] of [[181,34,1],[137,17,.68],[115,46,.78],[145,70,.4],[83,29,.43],[62,58,.59],[22,47,.34]]) {
          const swimmer = document.createElementNS(ns,'path')
          swimmer.setAttribute('d','M-21 -7Q-14 -6 -10 -1Q2 -13 19 0Q5 10 -10 1Q-15 6 -21 7Q-17 0 -21 -7Z')
          swimmer.setAttribute('style','translate:'+x+'px '+y+'px;scale:'+s)
          shoal.append(swimmer)
        }
        ocean.append(shoal)
        for (let i = 1; i <= 33; i++) {
          const b = document.createElement('i')
          b.style.setProperty('--x', ((i * 43) % 101) + '%')
          b.style.setProperty('--r', (i % 3 === 0 ? 1 + i % 4 : 3 + i * 13 % 11) + 'px')
          b.style.setProperty('--duration', (i % 8 + 10) + 's')
          b.style.setProperty('--delay', '-' + ((i * 2.773) % 16).toFixed(2) + 's')
          ocean.append(b)
        }
        host.prepend(ocean)
        let anchor = null
        const measure = () => {
          const top = host.getBoundingClientRect()
          const next = host.querySelector('[class*="_headline"]') ||
            host.querySelector('[data-composer-seat]') || host.querySelector('[data-composer-card]')
          if (next !== anchor) {
            if (anchor) ro.unobserve(anchor)
            if (next) ro.observe(next)
            anchor = next
          }
          let below = Math.min(top.height * .375, 375)
          if (anchor) below = Math.min(below, anchor.getBoundingClientRect().top - top.top - 19)
          actor.style.setProperty('--rift-free', Math.max(0, Math.round(below)) + 'px')
          actor.style.visibility = below < 66 ? 'hidden' : 'visible'
          ocean.toggleAttribute('data-rest', document.hidden || !top.width || !top.height)
        }
        const ro = new ResizeObserver(measure)
        ro.observe(host)
        measure()
        return {ocean,measure,dispose:()=>{ ro.disconnect(); ocean.remove() }}
      }

      function refresh() {
        tick = 0
        if (disposed) return
        for (const [host, layer] of entries) {
          if (!host.isConnected || !host.matches(HERO) || layer.ocean.parentElement !== host) {
            layer.dispose()
            entries.delete(host)
          }
        }
        for (const host of root.querySelectorAll(HERO)) {
          if (!entries.has(host)) entries.set(host,scene(host))
          else entries.get(host).measure()
        }
      }
      function schedule() {
        if (!disposed && !tick) tick = requestAnimationFrame(refresh)
      }
      const changes = new MutationObserver(list => {
        for (const change of list) {
          if (change.type === 'attributes' || (entries.size && !entries.keys().next().value.isConnected)) {
            schedule()
            return
          }
          for (const node of change.addedNodes) {
            if (node.nodeType !== 1 || node.hasAttribute('data-rift-ocean')) continue
            if (node.matches(HERO) || node.querySelector(HERO) || (entries.size && node.closest(HERO))) {
              schedule()
              return
            }
          }
          if (entries.size && change.removedNodes.length) schedule()
        }
      })
      changes.observe(root,{childList:true,subtree:true,attributes:true,attributeFilter:['data-content-phase','data-conversation-variant']})
      document.addEventListener('visibilitychange',schedule)
      window.addEventListener('resize',schedule)
      refresh()
      return () => {
        disposed = true
        if (tick) cancelAnimationFrame(tick)
        changes.disconnect()
        document.removeEventListener('visibilitychange',schedule)
        window.removeEventListener('resize',schedule)
        for (const layer of entries.values()) layer.dispose()
        entries.clear()
        style.remove()
        root.removeAttribute('data-rift-tide')
      }
    }

    return {
      name: 'dsh-rift-tide-client',
      inject: ['theme'],
      apply(ctx) { ctx.effect(mount, 'rift-tide: ocean home') }
    }
  }
})
