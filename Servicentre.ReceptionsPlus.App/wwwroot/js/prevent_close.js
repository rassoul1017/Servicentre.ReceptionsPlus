// wwwroot/scripts.js
window.timerRunning = false;

window.setTimerRunning = function (isRunning) {
    window.timerRunning = isRunning;
};

window.onbeforeunload = function (e) {
    if (window.timerRunning) {
        var message = 'Le Chronomètre est toujours en fonction, veuillez arrêter avant de quitter.';
        e.preventDefault(); // Standard method for most browsers
        e.returnValue = message; // For modern browsers
        return message; // For older browsers
    }
};
