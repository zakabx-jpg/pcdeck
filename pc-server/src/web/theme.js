(function () {
  try {
    var t = localStorage.getItem('pcdeck.web.theme');
    if (t && /^[a-z]+$/.test(t) && t !== 'cyan') {
      document.documentElement.setAttribute('data-theme', t);
    }
  } catch (e) {}
})();
