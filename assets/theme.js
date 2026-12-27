// اختيار الثيم للصفحة: ?theme=dark أو ?theme=light
// من غير المعامل، الثيم بيجي من إعداد المتصفح
(function () {
  try {
    var m = location.search.match(/[?&]theme=(dark|light)/);
    if (m) document.documentElement.className = m[1];
  } catch (e) { }
})();
