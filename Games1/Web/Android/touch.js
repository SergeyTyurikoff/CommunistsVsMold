{
    // This script is loaded only by the landscape APK, after Preview/game.js.
    document.body.classList.add('app');
    const overlay = document.createElement('div');
    overlay.id = 'touch-game';
    overlay.hidden = true;
    screenBox.append(overlay);

    const groups = {
        left: [
            ['move'], ['left', '←', 'Влево'], ['right', '→', 'Вправо'],
            ['run', 'БЕГ', 'Бег'], ['slide', 'ПОДКАТ', 'Подкат']
        ],
        center: [
            ['pause', 'ПАУЗА', 'Пауза'], ['act', 'ДЕЙСТВИЕ', 'Взаимодействие'],
            ['turbo', '⚡', 'Турбо']
        ],
        right: [
            ['aim'], ['switch', 'Q', 'Сменить оружие'],
            ['jump', 'ПРЫЖОК', 'Прыжок'], ['pounce', 'НАСКОК', 'Наскок'],
            ['ram', 'ТАРАН', 'Таран колесницей']
        ]
    };
    const controls = new Map();
    for (const [side, items] of Object.entries(groups)) {
        const group = document.createElement('div');
        group.className = 'touch-' + side;
        overlay.append(group);
        for (const [control, label, name] of items) {
            const element = document.createElement(label ? 'button' : 'div');
            element.dataset.control = control;
            if (label) {
                element.type = 'button';
                element.textContent = label;
                element.setAttribute('aria-label', name);
            } else {
                element.className = 'touch-stick';
                element.setAttribute('aria-hidden', 'true');
            }
            controls.set(control, element);
            group.append(element);
        }
    }

    const modeControls = {
        foot: ['move', 'aim', 'left', 'right', 'run', 'slide', 'jump', 'pounce', 'switch', 'act', 'turbo', 'pause'],
        cart: ['move', 'aim', 'left', 'right', 'jump', 'ram', 'switch', 'act', 'pause'],
        scene: ['act', 'pause'],
        paused: ['pause']
    };
    const contacts = new Map();
    const keyIndex = {left: 0, right: 1, run: 4, ram: 5};
    const keyboardKeys = new Set();
    let touchKeys = new Set();
    let mode, sceneId, sceneBeat, hasTarget, touchAiming = false;
    const queues = {key: [], mouse: []};
    function active(control) {
        for (const contact of contacts.values()) {
            if (contact.control === control) return contact;
        }
    }

    // Preview reads the live bindings from held for each frame.
    function syncHeld() {
        if (!contacts.size && !touchKeys.size) return;
        const next = new Set();
        for (const contact of contacts.values()) {
            const input = contact.control === 'move' ? contact.direction : contact.control;
            const letter = state?.keys?.[keyIndex[input]];
            if (letter) next.add(letter === '!' ? 'ShiftLeft' : 'Key' + letter);
        }
        for (const code of touchKeys) {
            if (!next.has(code) && !keyboardKeys.has(code)) held.delete(code);
        }
        for (const code of next) {
            if (!touchKeys.has(code) && held.has(code)) keyboardKeys.add(code);
            held.add(code);
        }
        touchKeys = next;
    }

    addEventListener('keydown', event => {
        if (blockForPause()) return;
        if (focused && document.activeElement === canvas && held.has(event.code) &&
            !event.ctrlKey && !event.altKey && !event.metaKey) keyboardKeys.add(event.code);
    });
    addEventListener('keyup', event => {
        keyboardKeys.delete(event.code);
        if (touchKeys.has(event.code)) held.add(event.code);
    });

    function discardActions(contact) {
        for (const slot of ['key', 'mouse']) {
            queues[slot] = contact ? queues[slot].filter(action => action.contact !== contact) : [];
        }
    }

    function syncAim(action) {
        const stick = active('aim');
        const touchPoint = action?.point ?? stick?.point;
        const canUseAim = pending.mouse == null || pending.mouse === 'fire';
        if (touchPoint && canUseAim) {
            aim = touchPoint;
            tracking = !!state.canAim;
            mouseHeld = !!stick?.point && (!action?.point || action.contact === stick);
            touchAiming = true;
        } else if (!touchPoint && touchAiming) {
            if (canUseAim) tracking = mouseHeld = false;
            touchAiming = false;
        }
    }

    // Frame reads aim immediately after take(). Deliver touch actions only when their slot is free.
    const takePreviewInput = take;
    take = () => {
        syncMode();
        if (blockForPause() || !focused || document.hidden || document.activeElement !== canvas) {
            return takePreviewInput();
        }
        // Let Preview handle Escape before delivering a shot that the transition might cancel.
        if (pending.key === 'close') {
            if (touchAiming && pending.mouse == null) tracking = mouseHeld = false;
            return takePreviewInput();
        }
        const key = pending.key == null ? queues.key.shift() : null;
        const mouse = pending.mouse == null ? queues.mouse.shift() : null;
        if (key) pending.key = key.command;
        if (mouse?.command === 'aim') mouse.contact.shot = null;
        syncAim(mouse);
        if (mouse) pending.mouse = mouse.command;
        return takePreviewInput();
    };

    function updateStick(contact, event) {
        const bounds = contact.target.getBoundingClientRect();
        const travel = bounds.width * .34;
        const x = (event.clientX - bounds.left - bounds.width / 2) / travel;
        const y = (event.clientY - bounds.top - bounds.height / 2) / travel;
        const distance = Math.hypot(x, y);
        const limit = Math.max(1, distance);
        contact.target.style.setProperty('--stick-x', x / limit * travel + 'px');
        contact.target.style.setProperty('--stick-y', y / limit * travel + 'px');
        if (contact.control === 'move') {
            const horizontal = x / limit;
            contact.direction = horizontal < -.22 ? 'left' : horizontal > .22 ? 'right' : null;
            // Measure the swipe from the initial touch, independently of horizontal movement.
            const vertical = (event.clientY - contact.startY) / travel;
            const command = vertical < 0 ? 'jump' : 'slide';
            if (Math.abs(vertical) <= .22) contact.verticalGesture = null;
            if (Math.abs(vertical) >= .45 && contact.verticalGesture !== command) {
                contact.verticalGesture = command;
                if (modeControls[mode].includes(command)) queues.key.push({contact, command});
            }
            return;
        }

        if (distance <= .22) {
            contact.point = null;
            contact.target.removeAttribute('data-firing');
            return;
        }

        // Map the stick to Preview's full 1280 × 720 canvas, including its corners.
        const point = {
            x: 640 * (1 + Math.max(-1, Math.min(1, x))),
            y: 360 * (1 + Math.max(-1, Math.min(1, y)))
        };
        if (!contact.point && !contact.shot) {
            contact.shot = {contact, command: 'aim', point};
            queues.mouse.push(contact.shot);
        }
        if (contact.shot) contact.shot.point = point;
        contact.point = point;
        contact.target.setAttribute('data-firing', '');
    }

    function clearControl(target) {
        target.removeAttribute('data-pressed');
        target.removeAttribute('data-firing');
        target.style.removeProperty('--stick-x');
        target.style.removeProperty('--stick-y');
    }

    function resetTouch() {
        const captured = [...contacts];
        contacts.clear();
        discardActions();
        syncHeld();
        if (touchAiming) tracking = mouseHeld = touchAiming = false;
        for (const [id, {target}] of captured) {
            clearControl(target);
            if (target.hasPointerCapture(id)) target.releasePointerCapture(id);
        }
    }

    function blockForPause() {
        if (pending.key !== 'pause') return false;
        resetTouch();
        pending.mouse = null;
        pending.rank = -1;
        tracking = mouseHeld = false;
        return true;
    }

    function findTarget() {
        return state?.draw?.find(item => item.action === 'target');
    }

    function syncMode() {
        const play = state && !state.menu && !state.panel && !state.done;
        const target = !!(play && !state.paused && findTarget());
        const nextMode = !play ? null : state.paused ? 'paused' : !state.canAim ? 'scene' :
            state.id?.startsWith('11.') ? 'cart' : 'foot';
        const beat = nextMode === 'scene' ? state.beat : undefined;
        if (mode !== nextMode || sceneId !== state?.id || sceneBeat !== beat) {
            resetTouch();
            mode = nextMode;
            sceneId = state?.id;
            sceneBeat = beat;
            overlay.hidden = !mode;
            const available = modeControls[mode] ?? [];
            for (const [control, element] of controls) element.hidden = !available.includes(control);
        }
        if (hasTarget !== target) {
            hasTarget = target;
            const act = controls.get('act');
            act.textContent = target ? 'ЦЕЛЬ' : 'ДЕЙСТВИЕ';
            act.setAttribute('aria-label', target ? 'Цель' : 'Взаимодействие');
        }
    }

    overlay.addEventListener('pointerdown', event => {
        const target = event.target.closest?.('[data-control]');
        if (!target || event.button !== 0) return;
        event.preventDefault();
        syncMode();
        const control = target.dataset.control;
        const isStick = control === 'move' || control === 'aim';
        if (!focused || document.hidden || !modeControls[mode]?.includes(control) ||
            controls.get(control) !== target || active(control) || contacts.has(event.pointerId)) return;

        canvas.focus({preventScroll: true});
        if (blockForPause()) return;
        if (control === 'pause') {
            pending.key = 'pause';
            blockForPause();
            return;
        }
        target.setPointerCapture(event.pointerId);
        const contact = {target, control, startY: event.clientY};
        contacts.set(event.pointerId, contact);
        target.setAttribute('data-pressed', '');

        if (isStick) {
            updateStick(contact, event);
        } else if (control === 'act') {
            const marker = findTarget();
            if (marker) {
                const point = {x: (marker.x || 0) + marker.w / 2, y: (marker.y || 0) + marker.h / 2};
                queues.mouse.push({contact, command: 'target', point});
            } else {
                queues.key.push({contact, command: state.canAim ? 'secret' : 'next'});
            }
        } else if (control === 'run' || control === 'ram') {
            const command = state.commands?.[keyIndex[control]];
            if (command) queues[command === 'fire' ? 'mouse' : 'key'].push({contact, command});
        } else if (['jump', 'slide', 'pounce', 'switch', 'turbo'].includes(control)) {
            queues.key.push({contact, command: control});
        }
        syncHeld();
    });

    overlay.addEventListener('pointermove', event => {
        syncMode();
        if (blockForPause()) return;
        const contact = contacts.get(event.pointerId);
        if (contact?.control !== 'move' && contact?.control !== 'aim') return;
        updateStick(contact, event);
        syncHeld();
    });

    function finishPointer(event) {
        syncMode();
        const contact = contacts.get(event.pointerId);
        if (!contact) return;
        contacts.delete(event.pointerId);
        clearControl(contact.target);
        if (event.type !== 'pointerup') discardActions(contact);
        if (!blockForPause()) syncHeld();
    }
    for (const type of ['pointerup', 'pointercancel', 'lostpointercapture']) {
        overlay.addEventListener(type, finishPointer);
    }
    overlay.addEventListener('contextmenu', event => event.preventDefault());

    function releaseOnBlur() {
        keyboardKeys.clear();
        resetTouch();
        pending.mouse = null;
        if (pending.key !== 'pause') {
            pending.key = null;
            pending.rank = 99;
        }
    }
    canvas.addEventListener('blur', releaseOnBlur);
    addEventListener('blur', releaseOnBlur);
    addEventListener('pagehide', releaseOnBlur);
    document.addEventListener('visibilitychange', () => {
        if (document.hidden) releaseOnBlur();
    });

    function syncTouch() {
        syncMode();
        if (!blockForPause() && focused && !document.hidden) syncHeld();
        requestAnimationFrame(syncTouch);
    }
    syncTouch();
}
