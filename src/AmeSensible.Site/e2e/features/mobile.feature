Feature: Use ÂmeSensible on a phone
	In order to help or be helped wherever I am
	As a visitor with a phone
	I want pages that fit my screen

Background:
	Given I use a phone

Scenario Outline: The pages never scroll sideways
	Given the distribution point "Resto du Sablon" serving "Food" 300 meters away
	And I open the home page
	When I choose the language "<language>" in the menu
	Then the page fits the width of the screen
	When I open the help points from the bottom navigation
	Then the page fits the width of the screen

	Examples:
		| language   |
		| Français   |
		| English    |
		| Nederlands |
		| Deutsch    |

Scenario: The menu closes when the visitor does not need it any more
	Given I open the home page
	When I open the menu
	Then the language choice is visible
	When I open the help points from the bottom navigation
	Then the language choice is hidden

Scenario: The list of help points comes before the map
	Given I open the home page
	When I open the help points from the bottom navigation
	Then the map is hidden
	When I ask for the map
	Then the map is visible

Scenario: The visitor opens a distribution point by touching its block
	Given the distribution point "Resto du Sablon" serving "Food" 300 meters away
	And I open the home page
	When I open the help points from the bottom navigation
	And I touch the address "Place du Grand Sablon, Bruxelles"
	Then I am on the page of the distribution point
