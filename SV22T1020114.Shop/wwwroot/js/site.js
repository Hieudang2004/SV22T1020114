// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
function addToCart(id) {
    fetch('/Cart/Add?id=' + id)
        .then(() => {
            alert("Đã thêm vào giỏ!");
        });
}