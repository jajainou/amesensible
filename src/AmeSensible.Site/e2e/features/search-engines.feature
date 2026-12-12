Feature: Be found by the search engines
	In order to be found by those who need help
	As the network
	I want every public page to describe itself to the search engines

Scenario: A distribution point is described by its own page
	Given the distribution point "Resto du Sablon" serving "Food" 300 meters away
	And I open the home page
	When I open the page of the distribution point 1
	Then the page is titled "Resto du Sablon, Restaurant solidaire – ÂmeSensible"
	And the page is described by "Restaurant solidaire, Place du Grand Sablon, Bruxelles · Nourriture · Lun-Ven 12:00-14:00"

Scenario: A distribution point that no longer exists is not listed
	Given I open the home page
	When I open the page of the distribution point 99
	Then the search engines are asked not to list the page

Scenario: Each language has its own address
	Given I open the home page
	When I open the address "/distribution-points?lang=en"
	Then the page is titled "Find help: meals, shelter, care – ÂmeSensible"
	And the reference address of the page is "/distribution-points?lang=en"

Scenario: The language chosen by the visitor replaces the one of the address
	Given I open the home page
	And I open the address "/?lang=fr"
	When I choose the language "English"
	Then the reference address of the page is "/"
	When I reload the page
	Then I see the title "Give or receive help near you"
