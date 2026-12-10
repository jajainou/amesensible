Feature: Find a distribution point
	In order to receive help by myself
	As a Soul In Need without any account
	I want to find the distribution points around me

Scenario: A visitor finds a distribution point nearby without logging in
	Given the distribution point "Resto du Sablon" serving "Food" 300 meters away
	And I open the home page
	When I follow "J'ai besoin d'aide"
	Then I see the distribution point "Resto du Sablon"

Scenario: A visitor is told when there is no distribution point nearby
	Given I open the home page
	When I follow "J'ai besoin d'aide"
	Then I am told that no distribution point is known in this area
