(function () {
  var touchMode = matchMedia("(pointer: coarse)").matches || navigator.maxTouchPoints > 0 || new URLSearchParams(location.search).get("touch") === "1";
  var playing = false;
  var resetPads = [];
  var controls = document.getElementById("phone-controls");
  function send(method, value) {
    if (!window.shrimpGame) return;
    if (value === undefined) window.shrimpGame.SendMessage("Phone Input", method);
    else window.shrimpGame.SendMessage("Phone Input", method, value);
  }
  function reset() { resetPads.forEach(function (fn) { fn(); }); send("SetMove", "0,0"); send("SetAim", "0,0"); send("JumpUp"); }
  function refresh() { controls.hidden = !touchMode || !playing; }
  window.setPhoneControlsVisible = function (value) { playing = value; if (!value) reset(); refresh(); };
  function joystick(id, method) {
    var pad = document.getElementById(id), knob = pad.querySelector(".knob"), pointer = null;
    function update(event) {
      var rect = pad.getBoundingClientRect(), radius = rect.width / 2;
      var x = (event.clientX - rect.left - radius) / radius;
      var y = -(event.clientY - rect.top - radius) / radius;
      var length = Math.max(1, Math.hypot(x, y)); x /= length; y /= length;
      knob.style.transform = "translate(" + (x * radius * .6) + "px," + (-y * radius * .6) + "px)";
      send(method, x.toFixed(3) + "," + y.toFixed(3));
    }
    function release(event) {
      if (event && event.pointerId !== pointer) return;
      pointer = null; knob.style.transform = ""; send(method, "0,0");
    }
    resetPads.push(function () { release(); });
    pad.addEventListener("pointerdown", function (event) {
      if (pointer !== null) return;
      event.preventDefault(); pointer = event.pointerId; pad.setPointerCapture(pointer); update(event);
    });
    pad.addEventListener("pointermove", function (event) { if (event.pointerId === pointer) { event.preventDefault(); update(event); } });
    pad.addEventListener("pointerup", release);
    pad.addEventListener("pointercancel", release);
    pad.addEventListener("lostpointercapture", release);
  }
  joystick("move-pad", "SetMove");
  joystick("aim-pad", "SetAim");
  var jump = document.getElementById("jump");
  jump.addEventListener("pointerdown", function (event) { event.preventDefault(); jump.setPointerCapture(event.pointerId); send("JumpDown"); });
  ["pointerup", "pointercancel", "lostpointercapture"].forEach(function (event) { jump.addEventListener(event, function () { send("JumpUp"); }); });
  window.addEventListener("blur", reset);
  window.addEventListener("orientationchange", reset);
  document.addEventListener("visibilitychange", function () { if (document.hidden) reset(); });
  refresh();
})();
