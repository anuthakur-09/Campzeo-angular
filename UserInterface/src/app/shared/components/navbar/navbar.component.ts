import { Component, OnInit } from '@angular/core';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [],
  templateUrl: './navbar.component.html',
  styleUrl: './navbar.component.css'
})
export class NavbarComponent implements OnInit {
ngOnInit() {
  window.addEventListener('scroll', () => {
    const navbar = document.getElementById('mainNavbar');

    if (window.scrollY > 20) {
      navbar?.classList.add('scrolled-nav');
      navbar?.classList.remove('transparent-nav');
    } else {
      navbar?.classList.add('transparent-nav');
      navbar?.classList.remove('scrolled-nav');
    }
  });
}
}
