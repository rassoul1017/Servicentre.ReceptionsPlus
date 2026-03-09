function copyToClipboard(text) {
    navigator.clipboard.writeText(text).then(function() {
        // Success
    }, function(err) {
        console.error('Could not copy text: ', err);
    });
}
