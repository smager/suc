(() => {
  const slides = [...document.querySelectorAll('.hero-slide')];
  const dots = [...document.querySelectorAll('.dot')];
  const prev = document.querySelector('.slider-arrow.prev');
  const next = document.querySelector('.slider-arrow.next');
  const hero = document.querySelector('.hero');
  const menu = document.querySelector('.main-nav');
  const toggle = document.querySelector('.menu-toggle');
  let current = 0;
  let timer;

  function showSlide(index) {
    current = (index + slides.length) % slides.length;
    slides.forEach((slide, i) => slide.classList.toggle('is-active', i === current));
    dots.forEach((dot, i) => dot.classList.toggle('is-active', i === current));
  }
  function start() {
    stop();
    timer = window.setInterval(() => showSlide(current + 1), 6000);
  }
  function stop() { if (timer) window.clearInterval(timer); }
  prev.addEventListener('click', () => { showSlide(current - 1); start(); });
  next.addEventListener('click', () => { showSlide(current + 1); start(); });
  dots.forEach((dot, i) => dot.addEventListener('click', () => { showSlide(i); start(); }));
  hero.addEventListener('mouseenter', stop);
  hero.addEventListener('mouseleave', start);
  document.addEventListener('visibilitychange', () => document.hidden ? stop() : start());

  toggle.addEventListener('click', () => {
    const opened = menu.classList.toggle('open');
    toggle.setAttribute('aria-expanded', String(opened));
  });
  menu.querySelectorAll('a').forEach(link => link.addEventListener('click', () => {
    menu.classList.remove('open');
    toggle.setAttribute('aria-expanded', 'false');
  }));
  const navLinks = [...menu.querySelectorAll('a:not(.nav-cta)')]
    .map(link => ({ link, id: link.hash.slice(1) }))
    .filter(item => item.id);
  const spySections = navLinks
    .filter(item => item.id !== 'top')
    .map(item => document.getElementById(item.id))
    .filter(Boolean);
  let lockedId = null;
  let lockTimer;
  function setActive(activeId) {
    navLinks.forEach(item => item.link.classList.toggle('active', item.id === activeId));
  }
  function updateActiveNav() {
    if (lockedId) return;
    const offset = 140;
    let activeId = 'top';
    spySections.forEach(section => {
      if (section.getBoundingClientRect().top <= offset) activeId = section.id;
    });
    if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 4 && spySections.length) {
      activeId = spySections[spySections.length - 1].id;
    }
    setActive(activeId);
  }
  navLinks.forEach(item => item.link.addEventListener('click', () => {
    lockedId = item.id;
    setActive(item.id);
    window.clearTimeout(lockTimer);
    lockTimer = window.setTimeout(() => { lockedId = null; updateActiveNav(); }, 1200);
  }));
  window.addEventListener('wheel', () => { lockedId = null; }, { passive: true });
  window.addEventListener('touchmove', () => { lockedId = null; }, { passive: true });
  window.addEventListener('scroll', updateActiveNav, { passive: true });
  window.addEventListener('resize', updateActiveNav);
  updateActiveNav();
  document.getElementById('year').textContent = new Date().getFullYear();
  start();
})();